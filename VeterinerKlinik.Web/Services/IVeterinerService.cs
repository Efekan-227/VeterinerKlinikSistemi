using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.ViewModels;

namespace VeterinerKlinik.Web.Services;

public interface IVeterinerService
{
    Task<List<Veteriner>> TumVeterinerleriGetirAsync(int? klinikId = null);
    Task<Veteriner?> IdIleGetirAsync(int id);
    Task<(bool Basarili, string? Hata, Veteriner? Veteriner)> OlusturAsync(VeterinerFormViewModel model);
    Task<(bool Basarili, string? Hata)> GuncelleAsync(VeterinerFormViewModel model);
    Task<(bool Basarili, string? Hata)> SilAsync(int id);
    Task<(bool Basarili, string? Hata)> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
    Task<bool> MusaitlikSilAsync(int musaitlikId);
}
