using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly IAsiKaydiService _asiKaydiService;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IKlinikService _klinikService;
    private readonly IVeterinerService _veterinerService;

    public AsiKayitlariController(
        IAsiKaydiService asiKaydiService,
        IEvcilHayvanService evcilHayvanService,
        IKlinikService klinikService,
        IVeterinerService veterinerService)
    {
        _asiKaydiService = asiKaydiService;
        _evcilHayvanService = evcilHayvanService;
        _klinikService = klinikService;
        _veterinerService = veterinerService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(DbInitializer.Roller.Admin);
    private bool IsVeteriner => User.IsInRole(DbInitializer.Roller.Veteriner);

    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var asilar = await _asiKaydiService.KullanicininAsilariniGetirAsync(KullaniciId, IsAdmin, IsVeteriner, evcilHayvanId);
        await HayvanlariYukleAsync(evcilHayvanId);
        return View(asilar);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        int? varsayilanKlinikId = null;
        if (IsVeteriner)
        {
            var veterinerler = await _veterinerService.TumVeterinerleriGetirAsync();
            varsayilanKlinikId = veterinerler.FirstOrDefault(v => v.ApplicationUserId == KullaniciId)?.KlinikId;
        }

        await HayvanlariYukleAsync(evcilHayvanId, varsayilanKlinikId);
        return View(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            KlinikId = varsayilanKlinikId,
            YapildigiTarih = DateTime.Today
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi model)
    {
        if (!ModelState.IsValid)
        {
            await HayvanlariYukleAsync(model.EvcilHayvanId, model.KlinikId);
            return View(model);
        }

        var (basarili, hata) = await _asiKaydiService.OlusturAsync(model, KullaniciId, IsAdmin, IsVeteriner);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Aşı kaydı eklenemedi.");
            await HayvanlariYukleAsync(model.EvcilHayvanId, model.KlinikId);
            return View(model);
        }

        TempData["Basari"] = "Aşı kaydı başarıyla eklendi.";
        return RedirectToAction(nameof(Index), new { evcilHayvanId = model.EvcilHayvanId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var asi = await _asiKaydiService.IdIleGetirAsync(id);
        if (asi is null)
        {
            return NotFound();
        }

        var yetkili = IsAdmin
            || asi.EvcilHayvan?.SahipId == KullaniciId
            || (IsVeteriner && await _evcilHayvanService.VeterinerinHastasiMiAsync(asi.EvcilHayvanId, KullaniciId));

        if (!yetkili)
        {
            return Forbid();
        }

        await HayvanlariYukleAsync(asi.EvcilHayvanId, asi.KlinikId);
        return View(asi);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydi model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await HayvanlariYukleAsync(model.EvcilHayvanId, model.KlinikId);
            return View(model);
        }

        var (basarili, hata) = await _asiKaydiService.GuncelleAsync(model, KullaniciId, IsAdmin, IsVeteriner);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Aşı kaydı güncellenemedi.");
            await HayvanlariYukleAsync(model.EvcilHayvanId, model.KlinikId);
            return View(model);
        }

        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var asi = await _asiKaydiService.IdIleGetirAsync(id);
        if (asi is null)
        {
            return NotFound();
        }

        var yetkili = IsAdmin
            || asi.EvcilHayvan?.SahipId == KullaniciId
            || (IsVeteriner && await _evcilHayvanService.VeterinerinHastasiMiAsync(asi.EvcilHayvanId, KullaniciId));

        if (!yetkili)
        {
            return Forbid();
        }

        return View(asi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _asiKaydiService.SilAsync(id, KullaniciId, IsAdmin, IsVeteriner);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task HayvanlariYukleAsync(int? seciliHayvanId = null, int? seciliKlinikId = null)
    {
        var hayvanlar = IsAdmin
            ? await _evcilHayvanService.TumHayvanlariGetirAsync()
            : IsVeteriner
                ? await _evcilHayvanService.VeterinerinHastalariniGetirAsync(KullaniciId)
                : await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(KullaniciId);

        var klinikler = await _klinikService.TumKlinikleriGetirAsync();

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliHayvanId);
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
    }
}
