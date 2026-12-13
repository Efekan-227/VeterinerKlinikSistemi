using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _context;

    public KlinikService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Klinik>> TumKlinikleriGetirAsync()
    {
        return await _context.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .OrderBy(k => k.Ad)
            .ToListAsync();
    }

    public async Task<Klinik?> IdIleGetirAsync(int id)
    {
        return await _context.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);
    }

    public async Task<Klinik> OlusturAsync(Klinik klinik)
    {
        _context.Klinikler.Add(klinik);
        await _context.SaveChangesAsync();
        return klinik;
    }

    public async Task<bool> GuncelleAsync(Klinik klinik)
    {
        var mevcut = await _context.Klinikler.FindAsync(klinik.Id);
        if (mevcut is null)
        {
            return false;
        }

        mevcut.Ad = klinik.Ad;
        mevcut.Sehir = klinik.Sehir;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        mevcut.AcilisSaati = klinik.AcilisSaati;
        mevcut.KapanisSaati = klinik.KapanisSaati;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(int id)
    {
        var mevcut = await _context.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .FirstOrDefaultAsync(k => k.Id == id);

        if (mevcut is null)
        {
            return (false, "Klinik bulunamadı.");
        }

        if (mevcut.Hizmetler.Any() || mevcut.Veterinerler.Any())
        {
            return (false, "Bu kliniğe bağlı hizmet veya veteriner bulunduğu için silinemez.");
        }

        _context.Klinikler.Remove(mevcut);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
