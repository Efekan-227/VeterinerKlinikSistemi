using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public interface IKlinikService
{
    Task<List<Klinik>> TumKlinikleriGetirAsync();
    Task<Klinik?> IdIleGetirAsync(int id);
    Task<Klinik> OlusturAsync(Klinik klinik);
    Task<bool> GuncelleAsync(Klinik klinik);
    Task<(bool Basarili, string? Hata)> SilAsync(int id);
}
