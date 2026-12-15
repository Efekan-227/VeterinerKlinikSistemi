using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public class RaporService : IRaporService
{
    private readonly ApplicationDbContext _context;

    public RaporService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinerDto>> VeterinerleriFiltreliGetirAsync(int? klinikId = null, string? uzmanlik = null)
    {
        var query = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .AsQueryable();

        if (klinikId.HasValue)
        {
            query = query.Where(v => v.KlinikId == klinikId.Value);
        }

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower();
            query = query.Where(v => v.UzmanlikAlanlari.ToLower().Contains(aranan));
        }

        return await query
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlanlari,
                KlinikId = v.KlinikId,
                KlinikAdi = v.Klinik != null ? v.Klinik.Ad : string.Empty,
                Hizmetler = v.VeterinerHizmetler
                    .Where(vh => vh.Hizmet != null)
                    .Select(vh => vh.Hizmet!.Ad)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(int? klinikId = null)
    {
        var hizmetQuery = _context.Hizmetler
            .Include(h => h.Klinik)
            .Include(h => h.Randevular)
            .AsQueryable();

        if (klinikId.HasValue)
        {
            hizmetQuery = hizmetQuery.Where(h => h.KlinikId == klinikId.Value);
        }

        return await hizmetQuery
            .Select(h => new HizmetCiroRaporDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                KlinikAdi = h.Klinik != null ? h.Klinik.Ad : string.Empty,
                RandevuSayisi = h.Randevular.Count(r =>
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi),
                TamamlananSayisi = h.Randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                ToplamCiro = h.Randevular
                    .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(r => (decimal?)r.Ucret) ?? 0m
            })
            .OrderByDescending(x => x.ToplamCiro)
            .ThenBy(x => x.HizmetAdi)
            .ToListAsync();
    }

    public async Task<(bool Bulundu, bool Yetkili, AsiTakvimiDto? Takvim)> EvcilHayvanAsiTakvimiGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
                .ThenInclude(a => a.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == evcilHayvanId);

        if (hayvan is null)
        {
            return (false, false, null);
        }

        var yetkili = isAdmin
            || hayvan.SahipId == kullaniciId
            || (isVeteriner && hayvan.Randevular.Any(r =>
                r.Veteriner != null && r.Veteriner.ApplicationUserId == kullaniciId));

        if (!yetkili)
        {
            return (true, false, null);
        }

        return (true, true, MapAsiTakvimi(hayvan));
    }

    public async Task<AsiTakvimiDto?> HayvanAdiIleAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var aranan = hayvanAdi.Trim().ToLower();
        var query = _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
                .ThenInclude(a => a.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .Where(h => h.Ad.ToLower() == aranan);

        if (!isAdmin)
        {
            if (isVeteriner)
            {
                query = query.Where(h => h.Randevular.Any(r =>
                    r.Veteriner != null && r.Veteriner.ApplicationUserId == kullaniciId));
            }
            else
            {
                query = query.Where(h => h.SahipId == kullaniciId);
            }
        }

        var hayvan = await query.FirstOrDefaultAsync();
        return hayvan is null ? null : MapAsiTakvimi(hayvan);
    }

    private static AsiTakvimiDto MapAsiTakvimi(EvcilHayvan hayvan)
    {
        var bugun = DateTime.Today;

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                KlinikAdi = a.Klinik?.Ad,
                Notlar = a.Notlar
            })
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiOzetDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                KlinikAdi = a.Klinik?.Ad,
                Notlar = a.Notlar
            })
            .ToList();

        return new AsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            EvcilHayvanAdi = hayvan.Ad,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        };
    }
}
