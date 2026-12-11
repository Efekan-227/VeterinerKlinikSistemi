using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public class HizmetService : IHizmetService
{
    private readonly ApplicationDbContext _context;

    public HizmetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Hizmet>> TumHizmetleriGetirAsync(int? klinikId = null)
    {
        var query = _context.Hizmetler
            .Include(h => h.Klinik)
            .AsQueryable();

        if (klinikId.HasValue)
        {
            query = query.Where(h => h.KlinikId == klinikId.Value);
        }

        return await query.OrderBy(h => h.Ad).ToListAsync();
    }

    public async Task<Hizmet?> IdIleGetirAsync(int id)
    {
        return await _context.Hizmetler
            .Include(h => h.Klinik)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<Hizmet> OlusturAsync(Hizmet hizmet)
    {
        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();
        return hizmet;
    }

    public async Task<bool> GuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await _context.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut is null)
        {
            return false;
        }

        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        mevcut.KlinikId = hizmet.KlinikId;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(int id)
    {
        var mevcut = await _context.Hizmetler
            .Include(h => h.Randevular)
            .Include(h => h.VeterinerHizmetler)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (mevcut is null)
        {
            return (false, "Hizmet bulunamadı.");
        }

        if (mevcut.Randevular.Any())
        {
            return (false, "Bu hizmete ait randevular bulunduğu için silinemez.");
        }

        if (mevcut.VeterinerHizmetler.Any())
        {
            _context.VeterinerHizmetler.RemoveRange(mevcut.VeterinerHizmetler);
        }

        _context.Hizmetler.Remove(mevcut);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
