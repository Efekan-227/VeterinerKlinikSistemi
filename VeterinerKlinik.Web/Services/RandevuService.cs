using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public class RandevuService : IRandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Randevu>> KullanicininRandevulariniGetirAsync(
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner)
    {
        var query = _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
                .ThenInclude(hz => hz!.Klinik)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (!isAdmin)
        {
            if (isVeteriner)
            {
                query = query.Where(r => r.Veteriner != null && r.Veteriner.ApplicationUserId == kullaniciId);
            }
            else
            {
                query = query.Where(r => r.EvcilHayvan != null && r.EvcilHayvan.SahipId == kullaniciId);
            }
        }

        return await query
            .OrderByDescending(r => r.BaslangicTarihi)
            .ToListAsync();
    }

    public async Task<Randevu?> IdIleGetirAsync(int id)
    {
        return await _context.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
                .ThenInclude(hz => hz!.Klinik)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<UygunHekimSaatDto>> UygunHekimleriVeSaatleriGetirAsync(int hizmetId, DateTime tarih)
    {
        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
        {
            return new List<UygunHekimSaatDto>();
        }

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.Date;
        var gunBitis = gunBaslangic.AddDays(1);

        var veterinerler = await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gununRandevulari = await _context.Randevular
            .Where(r =>
                r.BaslangicTarihi >= gunBaslangic &&
                r.BaslangicTarihi < gunBitis &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        var sonuclar = new List<UygunHekimSaatDto>();
        var sure = TimeSpan.FromMinutes(hizmet.SureDakika);
        var adim = TimeSpan.FromMinutes(30);

        foreach (var vet in veterinerler)
        {
            var gunMusaitlikleri = vet.Musaitlikler
                .Where(m => m.Gun == gun)
                .OrderBy(m => m.BaslangicSaati)
                .ToList();

            if (!gunMusaitlikleri.Any())
            {
                continue;
            }

            var vetRandevulari = gununRandevulari
                .Where(r => r.VeterinerId == vet.Id)
                .ToList();

            var uygunSaatler = new List<string>();

            foreach (var aralik in gunMusaitlikleri)
            {
                var adaySaat = aralik.BaslangicSaati;
                while (adaySaat + sure <= aralik.BitisSaati)
                {
                    var adayBaslangic = gunBaslangic.Add(adaySaat);
                    var adayBitis = adayBaslangic.Add(sure);

                    if (adayBaslangic > DateTime.Now)
                    {
                        var cakisiyor = vetRandevulari.Any(r =>
                        {
                            var rBas = r.BaslangicTarihi;
                            var rBit = r.BaslangicTarihi.AddMinutes(r.SureDakika);
                            return adayBaslangic < rBit && adayBitis > rBas;
                        });

                        if (!cakisiyor)
                        {
                            uygunSaatler.Add(adaySaat.ToString(@"hh\:mm"));
                        }
                    }

                    adaySaat = adaySaat.Add(adim);
                }
            }

            if (uygunSaatler.Any())
            {
                sonuclar.Add(new UygunHekimSaatDto
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlanlari = vet.UzmanlikAlanlari,
                    KlinikAdi = vet.Klinik?.Ad ?? string.Empty,
                    UygunSaatler = uygunSaatler
                });
            }
        }

        return sonuclar;
    }

    public async Task<(bool Basarili, string? Hata, Randevu? Randevu)> OlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicTarihi,
        string kullaniciId,
        bool isAdmin)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
        if (hayvan is null)
        {
            return (false, "Evcil hayvan bulunamadı.", null);
        }

        if (!isAdmin && hayvan.SahipId != kullaniciId)
        {
            return (false, "Sadece kendi evcil hayvanınız için randevu alabilirsiniz.", null);
        }

        var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null)
        {
            return (false, "Seçilen hizmet bulunamadı.", null);
        }

        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        if (veteriner is null)
        {
            return (false, "Seçilen veteriner hekim bulunamadı.", null);
        }

        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
        {
            return (false, $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.", null);
        }

        if (baslangicTarihi <= DateTime.Now)
        {
            return (false, "Geçmiş bir tarih veya saate randevu alınamaz.", null);
        }

        var randevuBaslangicSaati = baslangicTarihi.TimeOfDay;
        var randevuBitisSaati = randevuBaslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

        var musaitMi = veteriner.Musaitlikler.Any(m =>
            m.Gun == baslangicTarihi.DayOfWeek &&
            randevuBaslangicSaati >= m.BaslangicSaati &&
            randevuBitisSaati <= m.BitisSaati);

        if (!musaitMi)
        {
            return (false,
                $"{veteriner.AdSoyad} seçilen gün ve saat aralığında ({randevuBaslangicSaati:hh\\:mm}-{randevuBitisSaati:hh\\:mm}) müsait değil.",
                null);
        }

        var bitisTarihi = baslangicTarihi.AddMinutes(hizmet.SureDakika);
        var gunBas = baslangicTarihi.Date;
        var gunBit = gunBas.AddDays(1);

        var cakisanRandevu = await _context.Randevular
            .Where(r =>
                r.VeterinerId == veterinerId &&
                r.BaslangicTarihi >= gunBas &&
                r.BaslangicTarihi < gunBit &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();

        var cakisiyor = cakisanRandevu.FirstOrDefault(r =>
            baslangicTarihi < r.BaslangicTarihi.AddMinutes(r.SureDakika) &&
            bitisTarihi > r.BaslangicTarihi);

        if (cakisiyor is not null)
        {
            return (false,
                $"Seçilen saat ({baslangicTarihi:HH:mm}-{bitisTarihi:HH:mm}), hekimin {cakisiyor.BaslangicTarihi:HH:mm}-{cakisiyor.BaslangicTarihi.AddMinutes(cakisiyor.SureDakika):HH:mm} arasındaki başka bir randevusuyla çakışıyor.",
                null);
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicTarihi = baslangicTarihi,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        return (true, null, randevu);
    }

    public async Task<(bool Basarili, string? Hata)> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner,
        string? muayeneNotu = null)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        var kendiVeterineriMi = isVeteriner && randevu.Veteriner?.ApplicationUserId == kullaniciId;
        var kendiSahibiMi = randevu.EvcilHayvan?.SahipId == kullaniciId;

        if (yeniDurum == RandevuDurumu.IptalEdildi)
        {
            if (!isAdmin && !kendiSahibiMi)
            {
                return (false, "Bu randevuyu iptal etme yetkiniz yok.");
            }
        }
        else
        {
            if (!isAdmin && !kendiVeterineriMi)
            {
                return (false, "Randevu durumunu veya muayene notunu sadece Admin ya da ilgili veteriner güncelleyebilir.");
            }
        }

        randevu.Durum = yeniDurum;
        if (!string.IsNullOrWhiteSpace(muayeneNotu))
        {
            randevu.MuayeneNotu = muayeneNotu.Trim();
        }

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(int id, string kullaniciId, bool isAdmin)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
        {
            return (false, "Randevu bulunamadı.");
        }

        if (!isAdmin && randevu.EvcilHayvan?.SahipId != kullaniciId)
        {
            return (false, "Bu randevuyu silme yetkiniz yok.");
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();
        return (true, null);
    }
}
