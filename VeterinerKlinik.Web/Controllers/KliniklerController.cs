using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = DbInitializer.Roller.Admin)]
public class KliniklerController : Controller
{
    private readonly IKlinikService _klinikService;

    public KliniklerController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index()
    {
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        return View(klinikler);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Klinik());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Klinik klinik)
    {
        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        await _klinikService.OlusturAsync(klinik);
        TempData["Basari"] = "Klinik başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var klinik = await _klinikService.IdIleGetirAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Klinik klinik)
    {
        if (id != klinik.Id)
        {
            return BadRequest();
        }

        if (klinik.KapanisSaati <= klinik.AcilisSaati)
        {
            ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(klinik);
        }

        var guncellendi = await _klinikService.GuncelleAsync(klinik);
        if (!guncellendi)
        {
            return NotFound();
        }

        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var klinik = await _klinikService.IdIleGetirAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        return View(klinik);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _klinikService.SilAsync(id);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }
}
