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

    public AsiKayitlariController(
        IAsiKaydiService asiKaydiService,
        IEvcilHayvanService evcilHayvanService)
    {
        _asiKaydiService = asiKaydiService;
        _evcilHayvanService = evcilHayvanService;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool TumYetki => User.IsInRole(DbInitializer.Roller.Admin) || User.IsInRole(DbInitializer.Roller.Veteriner);

    public async Task<IActionResult> Index(int? evcilHayvanId)
    {
        var asilar = await _asiKaydiService.KullanicininAsilariniGetirAsync(KullaniciId, TumYetki, evcilHayvanId);
        await HayvanlariYukleAsync(evcilHayvanId);
        return View(asilar);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId)
    {
        await HayvanlariYukleAsync(evcilHayvanId);
        return View(new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            YapildigiTarih = DateTime.Today
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydi model)
    {
        if (!ModelState.IsValid)
        {
            await HayvanlariYukleAsync(model.EvcilHayvanId);
            return View(model);
        }

        var (basarili, hata) = await _asiKaydiService.OlusturAsync(model, KullaniciId, TumYetki);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Aşı kaydı eklenemedi.");
            await HayvanlariYukleAsync(model.EvcilHayvanId);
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

        if (!TumYetki && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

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
            return View(model);
        }

        var (basarili, hata) = await _asiKaydiService.GuncelleAsync(model, KullaniciId, TumYetki);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Aşı kaydı güncellenemedi.");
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

        if (!TumYetki && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(asi);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _asiKaydiService.SilAsync(id, KullaniciId, TumYetki);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task HayvanlariYukleAsync(int? seciliHayvanId = null)
    {
        var hayvanlar = TumYetki
            ? await _evcilHayvanService.TumHayvanlariGetirAsync()
            : await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(KullaniciId);

        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliHayvanId);
    }
}
