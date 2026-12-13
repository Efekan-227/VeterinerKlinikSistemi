using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public interface IRandevuService
{
    Task<List<Randevu>> KullanicininRandevulariniGetirAsync(string kullaniciId, bool isAdmin, bool isVeteriner);
    Task<Randevu?> IdIleGetirAsync(int id);
    Task<List<UygunHekimSaatDto>> UygunHekimleriVeSaatleriGetirAsync(int hizmetId, DateTime tarih);
    Task<(bool Basarili, string? Hata, Randevu? Randevu)> OlusturAsync(
        int evcilHayvanId,
        int hizmetId,
        int veterinerId,
        DateTime baslangicTarihi,
        string kullaniciId,
        bool isAdmin);
    Task<(bool Basarili, string? Hata)> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner,
        string? muayeneNotu = null);
    Task<(bool Basarili, string? Hata)> SilAsync(int id, string kullaniciId, bool isAdmin);
}
