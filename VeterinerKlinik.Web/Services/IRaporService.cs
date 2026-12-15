using VeterinerKlinik.Web.Models.Dtos;

namespace VeterinerKlinik.Web.Services;

public interface IRaporService
{
    Task<List<VeterinerDto>> VeterinerleriFiltreliGetirAsync(int? klinikId = null, string? uzmanlik = null);
    Task<List<HizmetCiroRaporDto>> HizmetCiroRaporuGetirAsync(int? klinikId = null);
    Task<(bool Bulundu, bool Yetkili, AsiTakvimiDto? Takvim)> EvcilHayvanAsiTakvimiGetirAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner);
    Task<AsiTakvimiDto?> HayvanAdiIleAsiTakvimiGetirAsync(
        string hayvanAdi,
        string kullaniciId,
        bool isAdmin,
        bool isVeteriner);
}
