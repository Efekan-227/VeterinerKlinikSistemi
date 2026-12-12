using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public interface IAsiKaydiService
{
    Task<List<AsiKaydi>> KullanicininAsilariniGetirAsync(string kullaniciId, bool tumYetki, int? evcilHayvanId = null);
    Task<AsiKaydi?> IdIleGetirAsync(int id);
    Task<(bool Basarili, string? Hata)> OlusturAsync(AsiKaydi asiKaydi, string kullaniciId, bool tumYetki);
    Task<(bool Basarili, string? Hata)> GuncelleAsync(AsiKaydi asiKaydi, string kullaniciId, bool tumYetki);
    Task<(bool Basarili, string? Hata)> SilAsync(int id, string kullaniciId, bool tumYetki);
}
