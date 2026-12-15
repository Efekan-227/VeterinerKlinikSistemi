using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
public class RaporlarController : Controller
{
    private readonly IKlinikService _klinikService;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;

    public RaporlarController(
        IKlinikService klinikService,
        IHizmetService hizmetService,
        IVeterinerService veterinerService)
    {
        _klinikService = klinikService;
        _hizmetService = hizmetService;
        _veterinerService = veterinerService;
    }

    public async Task<IActionResult> Index()
    {
        var isAdmin = User.IsInRole(DbInitializer.Roller.Admin);
        var isVeteriner = User.IsInRole(DbInitializer.Roller.Veteriner);
        int? vetKlinikId = null;

        if (!isAdmin && isVeteriner)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var vet = (await _veterinerService.TumVeterinerleriGetirAsync())
                .FirstOrDefault(v => v.ApplicationUserId == userId);

            if (vet is not null)
            {
                vetKlinikId = vet.KlinikId;
                ViewBag.VeterinerKlinikId = vet.KlinikId;
                ViewBag.VeterinerKlinikAdi = vet.Klinik?.Ad ?? "Kliniğim";
            }
        }

        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        if (vetKlinikId.HasValue)
        {
            klinikler = klinikler.Where(k => k.Id == vetKlinikId.Value).ToList();
        }

        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync(vetKlinikId);

        ViewBag.Klinikler = new SelectList(klinikler, "Id", "Ad", vetKlinikId);
        ViewBag.Hizmetler = new SelectList(hizmetler, "Id", "Ad");
        return View();
    }
}
