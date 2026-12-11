using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Services;

public interface IHizmetService
{
    Task<List<Hizmet>> TumHizmetleriGetirAsync(int? klinikId = null);
    Task<Hizmet?> IdIleGetirAsync(int id);
    Task<Hizmet> OlusturAsync(Hizmet hizmet);
    Task<bool> GuncelleAsync(Hizmet hizmet);
    Task<(bool Basarili, string? Hata)> SilAsync(int id);
}
