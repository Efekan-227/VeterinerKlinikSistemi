using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IKlinikService _klinikService;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;

    public RandevularController(
        IRandevuService randevuService,
        IEvcilHayvanService evcilHayvanService,
        IKlinikService klinikService,
        IHizmetService hizmetService,
        IVeterinerService veterinerService)
    {
        _randevuService = randevuService;
        _evcilHayvanService = evcilHayvanService;
        _klinikService = klinikService;
        _hizmetService = hizmetService;
        _veterinerService = veterinerService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(DbInitializer.Roller.Admin);
    private bool IsVeteriner => User.IsInRole(DbInitializer.Roller.Veteriner);

    public async Task<IActionResult> Index()
    {
        var randevular = await _randevuService.KullanicininRandevulariniGetirAsync(KullaniciId, IsAdmin, IsVeteriner);
        return View(randevular);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await _randevuService.IdIleGetirAsync(id);
        if (randevu is null)
        {
            return NotFound();
        }

        if (!ErisimYetkisiVarMi(randevu))
        {
            return Forbid();
        }

        return View(randevu);
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    public async Task<IActionResult> Create()
    {
        await SecenekleriYukleAsync();
        return View(new RandevuOlusturViewModel());
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriYukleAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
            return View(model);
        }

        var baslangic = model.Tarih.Date.Add(model.Saat);
        var (basarili, hata, _) = await _randevuService.OlusturAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            baslangic,
            KullaniciId,
            IsAdmin);

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Randevu oluşturulamadı.");
            await SecenekleriYukleAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
            return View(model);
        }

        TempData["Basari"] = "Randevu talebiniz 'Bekliyor' durumunda oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
    {
        var sonuclar = await _randevuService.UygunHekimleriVeSaatleriGetirAsync(hizmetId, tarih);
        return Json(sonuclar);
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await _randevuService.IdIleGetirAsync(id);
        if (randevu is null)
        {
            return NotFound();
        }

        if (!IsAdmin && randevu.Veteriner?.ApplicationUserId != KullaniciId)
        {
            return Forbid();
        }

        return View(randevu);
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RandevuDurumu durum, string? muayeneNotu)
    {
        var (basarili, hata) = await _randevuService.DurumGuncelleAsync(
            id, durum, KullaniciId, IsAdmin, IsVeteriner, muayeneNotu);

        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Randevu durumu ve muayene notu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var (basarili, hata) = await _randevuService.DurumGuncelleAsync(
            id, RandevuDurumu.Onaylandi, KullaniciId, IsAdmin, IsVeteriner);

        TempData[basarili ? "Basari" : "Hata"] = basarili ? "Randevu onaylandı." : hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var (basarili, hata) = await _randevuService.DurumGuncelleAsync(
            id, RandevuDurumu.Reddedildi, KullaniciId, IsAdmin, IsVeteriner);

        TempData[basarili ? "Basari" : "Hata"] = basarili ? "Randevu reddedildi." : hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var (basarili, hata) = await _randevuService.DurumGuncelleAsync(
            id, RandevuDurumu.IptalEdildi, KullaniciId, IsAdmin, IsVeteriner);

        TempData[basarili ? "Basari" : "Hata"] = basarili ? "Randevu iptal edildi." : hata;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await _randevuService.IdIleGetirAsync(id);
        if (randevu is null)
        {
            return NotFound();
        }

        if (!IsAdmin && randevu.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(randevu);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _randevuService.SilAsync(id, KullaniciId, IsAdmin);
        TempData[basarili ? "Basari" : "Hata"] = basarili ? "Randevu silindi." : hata;
        return RedirectToAction(nameof(Index));
    }

    private bool ErisimYetkisiVarMi(Randevu randevu)
    {
        if (IsAdmin) return true;
        if (IsVeteriner && randevu.Veteriner?.ApplicationUserId == KullaniciId) return true;
        if (randevu.EvcilHayvan?.SahipId == KullaniciId) return true;
        return false;
    }

    private async Task SecenekleriYukleAsync(int? hayvanId = null, int? hizmetId = null, int? veterinerId = null)
    {
        var hayvanlar = IsAdmin
            ? await _evcilHayvanService.TumHayvanlariGetirAsync()
            : await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(KullaniciId);

        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync();
        var veterinerler = await _veterinerService.TumVeterinerleriGetirAsync();

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", hayvanId);
        ViewBag.Klinikler = klinikler;
        ViewBag.Hizmetler = hizmetler;
        ViewBag.Veterinerler = veterinerler;
        ViewBag.SeciliHizmetId = hizmetId;
        ViewBag.SeciliVeterinerId = veterinerId;
    }
}
