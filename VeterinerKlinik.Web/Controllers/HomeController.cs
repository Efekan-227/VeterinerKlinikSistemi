using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Models;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly IKlinikService _klinikService;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;

    public HomeController(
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
        var klinikler = await _klinikService.TumKlinikleriGetirAsync();
        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync();
        var veterinerler = await _veterinerService.TumVeterinerleriGetirAsync();

        var model = new HomeIndexViewModel
        {
            KlinikSayisi = klinikler.Count,
            HizmetSayisi = hizmetler.Count,
            VeterinerSayisi = veterinerler.Count,
            Klinikler = klinikler.Take(4).ToList(),
            Hizmetler = hizmetler.Take(6).ToList()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
