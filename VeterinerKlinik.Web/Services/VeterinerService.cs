using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<Veteriner>> TumVeterinerleriGetirAsync(int? klinikId = null)
    {
        var query = _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .AsQueryable();

        if (klinikId.HasValue)
        {
            query = query.Where(v => v.KlinikId == klinikId.Value);
        }

        return await query.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public async Task<Veteriner?> IdIleGetirAsync(int id)
    {
        return await _context.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinerHizmetler)
                .ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);
    }

    public async Task<(bool Basarili, string? Hata, Veteriner? Veteriner)> OlusturAsync(VeterinerFormViewModel model)
    {
        string? userId = null;

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                return (false, "E-posta girildiğinde veteriner hesabı için şifre de girilmelidir.", null);
            }

            var mevcutKullanici = await _userManager.FindByEmailAsync(model.Email);
            if (mevcutKullanici is not null)
            {
                return (false, "Bu e-posta adresi ile kayıtlı bir kullanıcı zaten var.", null);
            }

            var yeniKullanici = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var userResult = await _userManager.CreateAsync(yeniKullanici, model.Password);
            if (!userResult.Succeeded)
            {
                var hatalar = string.Join(" ", userResult.Errors.Select(e => e.Description));
                return (false, hatalar, null);
            }

            await _userManager.AddToRoleAsync(yeniKullanici, DbInitializer.Roller.Veteriner);
            userId = yeniKullanici.Id;
        }

        var veteriner = new Veteriner
        {
            KlinikId = model.KlinikId,
            AdSoyad = model.AdSoyad,
            UzmanlikAlanlari = model.UzmanlikAlanlari,
            ApplicationUserId = userId
        };

        var gecerliHizmetIdleri = await _context.Hizmetler
            .Where(h => h.KlinikId == model.KlinikId && model.SeciliHizmetIdleri.Contains(h.Id))
            .Select(h => h.Id)
            .ToListAsync();

        foreach (var hizmetId in gecerliHizmetIdleri)
        {
            veteriner.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                HizmetId = hizmetId
            });
        }

        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        return (true, null, veteriner);
    }

    public async Task<(bool Basarili, string? Hata)> GuncelleAsync(VeterinerFormViewModel model)
    {
        var mevcut = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == model.Id);

        if (mevcut is null)
        {
            return (false, "Veteriner bulunamadı.");
        }

        mevcut.KlinikId = model.KlinikId;
        mevcut.AdSoyad = model.AdSoyad;
        mevcut.UzmanlikAlanlari = model.UzmanlikAlanlari;

        mevcut.VeterinerHizmetler.Clear();
        var gecerliHizmetIdleri = await _context.Hizmetler
            .Where(h => h.KlinikId == model.KlinikId && model.SeciliHizmetIdleri.Contains(h.Id))
            .Select(h => h.Id)
            .ToListAsync();

        foreach (var hizmetId in gecerliHizmetIdleri)
        {
            mevcut.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = mevcut.Id,
                HizmetId = hizmetId
            });
        }

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> SilAsync(int id)
    {
        var mevcut = await _context.Veterinerler
            .Include(v => v.Randevular)
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (mevcut is null)
        {
            return (false, "Veteriner bulunamadı.");
        }

        if (mevcut.Randevular.Any())
        {
            return (false, "Bu veterinere ait randevular bulunduğu için silinemez.");
        }

        _context.VeterinerHizmetler.RemoveRange(mevcut.VeterinerHizmetler);
        _context.VeterinerMusaitlikler.RemoveRange(mevcut.Musaitlikler);
        _context.Veterinerler.Remove(mevcut);

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Basarili, string? Hata)> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik)
    {
        if (musaitlik.BitisSaati <= musaitlik.BaslangicSaati)
        {
            return (false, "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        var cakisanVarMi = await _context.VeterinerMusaitlikler.AnyAsync(m =>
            m.VeterinerId == musaitlik.VeterinerId &&
            m.Gun == musaitlik.Gun &&
            musaitlik.BaslangicSaati < m.BitisSaati &&
            musaitlik.BitisSaati > m.BaslangicSaati);

        if (cakisanVarMi)
        {
            return (false, "Bu gün için mevcut bir müsaitlik aralığı ile çakışma var.");
        }

        _context.VeterinerMusaitlikler.Add(musaitlik);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task<bool> MusaitlikSilAsync(int musaitlikId)
    {
        var mevcut = await _context.VeterinerMusaitlikler.FindAsync(musaitlikId);
        if (mevcut is null)
        {
            return false;
        }

        _context.VeterinerMusaitlikler.Remove(mevcut);
        await _context.SaveChangesAsync();
        return true;
    }
}
