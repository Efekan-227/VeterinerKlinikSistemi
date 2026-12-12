using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IWebHostEnvironment _environment;

    public EvcilHayvanlarController(
        IEvcilHayvanService evcilHayvanService,
        IWebHostEnvironment environment)
    {
        _evcilHayvanService = evcilHayvanService;
        _environment = environment;
    }

    private string KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool IsAdmin => User.IsInRole(DbInitializer.Roller.Admin);
    private bool IsVeteriner => User.IsInRole(DbInitializer.Roller.Veteriner);

    public async Task<IActionResult> Index()
    {
        var hayvanlar = IsAdmin
            ? await _evcilHayvanService.TumHayvanlariGetirAsync()
            : IsVeteriner
                ? await _evcilHayvanService.VeterinerinHastalariniGetirAsync(KullaniciId)
                : await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(KullaniciId);

        return View(hayvanlar);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _evcilHayvanService.IdIleGetirAsync(id);
        if (hayvan is null)
        {
            return NotFound();
        }

        var yetkili = IsAdmin
            || hayvan.SahipId == KullaniciId
            || (IsVeteriner && await _evcilHayvanService.VeterinerinHastasiMiAsync(id, KullaniciId));

        if (!yetkili)
        {
            return Forbid();
        }

        return View(hayvan);
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    public IActionResult Create()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (basarili, hata, _) = await _evcilHayvanService.OlusturAsync(
            model,
            KullaniciId,
            _environment.WebRootPath);

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["Basari"] = "Evcil hayvan başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _evcilHayvanService.IdIleGetirAsync(id);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!IsAdmin && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografUrl = hayvan.FotografUrl
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (basarili, hata) = await _evcilHayvanService.GuncelleAsync(
            model,
            KullaniciId,
            IsAdmin,
            _environment.WebRootPath);

        if (!basarili)
        {
            ModelState.AddModelError(string.Empty, hata ?? "Güncelleme başarısız.");
            return View(model);
        }

        TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _evcilHayvanService.IdIleGetirAsync(id);
        if (hayvan is null)
        {
            return NotFound();
        }

        if (!IsAdmin && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var (basarili, hata) = await _evcilHayvanService.SilAsync(id, KullaniciId, IsAdmin);
        if (!basarili)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }
}
