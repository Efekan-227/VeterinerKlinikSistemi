using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    private static readonly string[] IzinVerilenUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaksimumDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

    private readonly ApplicationDbContext _context;

    public EvcilHayvanService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<EvcilHayvan>> KullanicininHayvanlariniGetirAsync(string sahipId)
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
                    .ThenInclude(hz => hz!.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<List<EvcilHayvan>> VeterinerinHastalariniGetirAsync(string veterinerUserId)
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
                    .ThenInclude(hz => hz!.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .Where(h => h.Randevular.Any(r =>
                r.Veteriner != null && r.Veteriner.ApplicationUserId == veterinerUserId))
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<bool> VeterinerinHastasiMiAsync(int evcilHayvanId, string veterinerUserId)
    {
        return await _context.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == evcilHayvanId &&
            r.Veteriner != null &&
            r.Veteriner.ApplicationUserId == veterinerUserId);
    }

    public async Task<List<EvcilHayvan>> TumHayvanlariGetirAsync()
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Hizmet)
                    .ThenInclude(hz => hz!.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<EvcilHayvan?> IdIleGetirAsync(int id)
    {
        return await _context.EvcilHayvanlar
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .ThenInclude(a => a.Klinik)
            .Include(h => h.Randevular.OrderByDescending(r => r.BaslangicTarihi))
                .ThenInclude(r => r.Hizmet)
                    .ThenInclude(hz => hz!.Klinik)
            .Include(h => h.Randevular)
                .ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<(bool Basarili, string? Hata, EvcilHayvan? Hayvan)> OlusturAsync(
        EvcilHayvanFormViewModel model,
        string sahipId,
        string webRootPath)
    {
        if (model.DogumTarihi > DateTime.Today)
        {
            return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.", null);
        }

        string? fotografUrl = null;
        if (model.Fotograf is not null && model.Fotograf.Length > 0)
        {
            var (dosyaBasarili, dosyaHata, yol) = await FotografKaydetAsync(model.Fotograf, webRootPath);
            if (!dosyaBasarili)
            {
                return (false, dosyaHata, null);
            }
            fotografUrl = yol;
        }

        var hayvan = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografUrl = fotografUrl,
            SahipId = sahipId
        };

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        return (true, null, hayvan);
    }

    public async Task<(bool Basarili, string? Hata)> GuncelleAsync(
        EvcilHayvanFormViewModel model,
        string kullaniciId,
        bool tumYetki,
        string webRootPath)
    {
        var mevcut = await _context.EvcilHayvanlar.FindAsync(model.Id);
        if (mevcut is null)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        if (!tumYetki && mevcut.SahipId != kullaniciId)
        {
            return (false, "Bu evcil hayvanı düzenleme yetkiniz yok.");
        }

        if (model.DogumTarihi > DateTime.Today)
        {
            return (false, "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (model.Fotograf is not null && model.Fotograf.Length > 0)
        {
            var (dosyaBasarili, dosyaHata, yol) = await FotografKaydetAsync(model.Fotograf, webRootPath);
            if (!dosyaBasarili)
            {
                return (false, dosyaHata);
            }
            mevcut.FotografUrl = yol;
        }

        mevcut.Ad = model.Ad.Trim();
        mevcut.Tur = model.Tur.Trim();
        mevcut.Irk = model.Irk.Trim();
        mevcut.DogumTarihi = model.DogumTarihi;
        mevcut.Kilo = model.Kilo;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(int id, string kullaniciId, bool tumYetki)
    {
        var mevcut = await _context.EvcilHayvanlar
            .Include(h => h.Randevular)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (mevcut is null)
        {
            return (false, "Evcil hayvan bulunamadı.");
        }

        if (!tumYetki && mevcut.SahipId != kullaniciId)
        {
            return (false, "Bu evcil hayvanı silme yetkiniz yok.");
        }

        if (mevcut.Randevular.Any())
        {
            return (false, "Bu evcil hayvana ait randevular bulunduğu için silinemez.");
        }

        _context.AsiKayitlari.RemoveRange(mevcut.AsiKayitlari);
        _context.EvcilHayvanlar.Remove(mevcut);
        await _context.SaveChangesAsync();

        return (true, null);
    }

    private static async Task<(bool Basarili, string? Hata, string? Yol)> FotografKaydetAsync(IFormFile dosya, string webRootPath)
    {
        if (dosya.Length > MaksimumDosyaBoyutu)
        {
            return (false, "Fotoğraf boyutu en fazla 5 MB olabilir.", null);
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinVerilenUzantilar.Contains(uzanti))
        {
            return (false, "Sadece .jpg, .jpeg, .png veya .webp uzantılı fotoğraflar yüklenebilir.", null);
        }

        var klasor = Path.Combine(webRootPath, "uploads", "pets");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream);

        return (true, null, $"/uploads/pets/{dosyaAdi}");
    }
}
