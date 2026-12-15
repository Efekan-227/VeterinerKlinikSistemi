namespace VeterinerKlinik.Web.Models.Dtos;

public class AsiOzetDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? KlinikAdi { get; set; }
    public string? Notlar { get; set; }
}

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public List<AsiOzetDto> GecmisAsilar { get; set; } = new();
    public List<AsiOzetDto> YaklasanAsilar { get; set; } = new();
}
