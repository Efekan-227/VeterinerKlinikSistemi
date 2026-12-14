using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public class AsiKaydiService : IAsiKaydiService
{
    private readonly ApplicationDbContext _context;

    public AsiKaydiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AsiKaydi>> KullanicininAsilariniGetirAsync(
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner,
        int? evcilHayvanId = null)
    {
        var query = _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Include(a => a.Klinik)
            .AsQueryable();

        if (!isAdmin)
        {
            if (isVeteriner)
            {
                query = query.Where(a => a.EvcilHayvan != null &&
                    a.EvcilHayvan.Randevular.Any(r =>
                        r.Veteriner != null && r.Veteriner.ApplicationUserId == kullaniciId));
            }
            else
            {
                query = query.Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == kullaniciId);
            }
        }

        if (evcilHayvanId.HasValue)
        {
            query = query.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        }

        return await query
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();
    }

    public async Task<AsiKaydi?> IdIleGetirAsync(int id)
    {
        return await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Include(a => a.Klinik)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<(bool Basarili, string? Hata)> OlusturAsync(
        AsiKaydi asiKaydi,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(asiKaydi.EvcilHayvanId);
        if (hayvan is null)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        if (!await ErisimYetkisiVarMiAsync(hayvan, kullaniciId, isAdmin, isVeteriner))
        {
            return (false, "Bu evcil hayvana aşı kaydı ekleme yetkiniz yok.");
        }

        if (asiKaydi.SonrakiDozTarihi.HasValue && asiKaydi.SonrakiDozTarihi.Value < asiKaydi.YapildigiTarih)
        {
            return (false, "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");
        }

        _context.AsiKayitlari.Add(asiKaydi);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> GuncelleAsync(
        AsiKaydi asiKaydi,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var mevcut = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiKaydi.Id);

        if (mevcut is null || mevcut.EvcilHayvan is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        if (!await ErisimYetkisiVarMiAsync(mevcut.EvcilHayvan, kullaniciId, isAdmin, isVeteriner))
        {
            return (false, "Bu aşı kaydını düzenleme yetkiniz yok.");
        }

        if (asiKaydi.SonrakiDozTarihi.HasValue && asiKaydi.SonrakiDozTarihi.Value < asiKaydi.YapildigiTarih)
        {
            return (false, "Sonraki doz tarihi yapıldığı tarihten önce olamaz.");
        }

        mevcut.KlinikId = asiKaydi.KlinikId;
        mevcut.AsiAdi = asiKaydi.AsiAdi.Trim();
        mevcut.YapildigiTarih = asiKaydi.YapildigiTarih;
        mevcut.SonrakiDozTarihi = asiKaydi.SonrakiDozTarihi;
        mevcut.Notlar = asiKaydi.Notlar;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(
        int id,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var mevcut = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (mevcut is null || mevcut.EvcilHayvan is null)
        {
            return (false, "Aşı kaydı bulunamadı.");
        }

        if (!await ErisimYetkisiVarMiAsync(mevcut.EvcilHayvan, kullaniciId, isAdmin, isVeteriner))
        {
            return (false, "Bu aşı kaydını silme yetkiniz yok.");
        }

        _context.AsiKayitlari.Remove(mevcut);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private async Task<bool> ErisimYetkisiVarMiAsync(
        EvcilHayvan hayvan,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        if (isAdmin || hayvan.SahipId == kullaniciId)
        {
            return true;
        }

        if (isVeteriner)
        {
            return await _context.Randevular.AnyAsync(r =>
                r.EvcilHayvanId == hayvan.Id &&
                r.Veteriner != null &&
                r.Veteriner.ApplicationUserId == kullaniciId);
        }

        return false;
    }
}
