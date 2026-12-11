using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = DbInitializer.Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly IHizmetService _hizmetService;
    private readonly IKlinikService _klinikService;

    public HizmetlerController(IHizmetService hizmetService, IKlinikService klinikService)
    {
        _hizmetService = hizmetService;
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index(int? klinikId)
    {
        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync(klinikId);
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", klinikId);
        return View(hizmetler);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await KlinikleriYukleAsync();
        return View(new Hizmet());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet hizmet)
    {
        if (!ModelState.IsValid)
        {
            await KlinikleriYukleAsync(hizmet.KlinikId);
            return View(hizmet);
        }

        await _hizmetService.OlusturAsync(hizmet);
        TempData["Basari"] = "Hizmet başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _hizmetService.IdIleGetirAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        await KlinikleriYukleAsync(hizmet.KlinikId);
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet hizmet)
    {
        if (id != hizmet.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await KlinikleriYukleAsync(hizmet.KlinikId);
            return View(hizmet);
        }

        var guncellendi = await _hizmetService.GuncelleAsync(hizmet);
        if (!guncellendi)
        {
            return NotFound();
        }

        TempData["Basari"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _hizmetService.IdIleGetirAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _hizmetService.SilAsync(id);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikleriYukleAsync(int? seciliKlinikId = null)
    {
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
    }
}
