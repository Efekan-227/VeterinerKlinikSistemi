using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Controllers;

[Authorize(Roles = DbInitializer.Roller.Admin)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            KlinikSayisi = await _context.Klinikler.CountAsync(),
            HizmetSayisi = await _context.Hizmetler.CountAsync(),
            VeterinerSayisi = await _context.Veterinerler.CountAsync(),
            EvcilHayvanSayisi = await _context.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _context.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            ToplamRandevuSayisi = await _context.Randevular.CountAsync()
        };

        return View(model);
    }
}
