using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public interface IEvcilHayvanService
{
    Task<List<EvcilHayvan>> KullanicininHayvanlariniGetirAsync(string sahipId);
    Task<List<EvcilHayvan>> TumHayvanlariGetirAsync();
    Task<EvcilHayvan?> IdIleGetirAsync(int id);
    Task<(bool Basarili, string? Hata, EvcilHayvan? Hayvan)> OlusturAsync(EvcilHayvanFormViewModel model, string sahipId, string webRootPath);
    Task<(bool Basarili, string? Hata)> GuncelleAsync(EvcilHayvanFormViewModel model, string kullaniciId, bool tumYetki, string webRootPath);
    Task<(bool Basarili, string? Hata)> SilAsync(int id, string kullaniciId, bool tumYetki);
}
