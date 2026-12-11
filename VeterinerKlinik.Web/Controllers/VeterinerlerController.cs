using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = DbInitializer.Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IKlinikService _klinikService;
    private readonly IHizmetService _hizmetService;

    public VeterinerlerController(
        IVeterinerService veterinerService,
        IKlinikService klinikService,
        IHizmetService hizmetService)
    {
        _veterinerService = veterinerService;
        _klinikService = klinikService;
        _hizmetService = hizmetService;
    }

    public async Task<IActionResult> Index(int? klinikId)
    {
        var veterinerler = await _veterinerService.TumVeterinerleriGetirAsync(klinikId);
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", klinikId);
        return View(veterinerler);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await SecenekleriYukleAsync();
        return View(new VeterinerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriYukleAsync(model.KlinikId);
            return View(model);
        }

        var (basarili, hata, _) = await _veterinerService.OlusturAsync(model);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Veteriner eklenirken bir hata oluştu.");
            await SecenekleriYukleAsync(model.KlinikId);
            return View(model);
        }

        TempData["Basari"] = "Veteriner başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await _veterinerService.IdIleGetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            KlinikId = veteriner.KlinikId,
            AdSoyad = veteriner.AdSoyad,
            UzmanlikAlanlari = veteriner.UzmanlikAlanlari,
            SeciliHizmetIdleri = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
            Email = veteriner.ApplicationUser?.Email
        };

        await SecenekleriYukleAsync(model.KlinikId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriYukleAsync(model.KlinikId);
            return View(model);
        }

        var (basarili, hata) = await _veterinerService.GuncelleAsync(model);
        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Güncelleme başarısız.");
            await SecenekleriYukleAsync(model.KlinikId);
            return View(model);
        }

        TempData["Basari"] = "Veteriner bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await _veterinerService.IdIleGetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _veterinerService.SilAsync(id);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Musaitlikler(int id)
    {
        var veteriner = await _veterinerService.IdIleGetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
    {
        var musaitlik = new VeterinerMusaitlik
        {
            VeterinerId = veterinerId,
            Gun = gun,
            BaslangicSaati = baslangicSaati,
            BitisSaati = bitisSaati
        };

        var (basarili, hata) = await _veterinerService.MusaitlikEkleAsync(musaitlik);
        if (!basarili)
        {
            TempData["Hata"] = hata;
        }
        else
        {
            TempData["Basari"] = "Müsaitlik saati eklendi.";
        }

        return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        await _veterinerService.MusaitlikSilAsync(id);
        TempData["Basari"] = "Müsaitlik saati silindi.";
        return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
    }

    private async Task SecenekleriYukleAsync(int? seciliKlinikId = null)
    {
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", seciliKlinikId);
        ViewBag.Hizmetler = hizmetler;
    }
}
