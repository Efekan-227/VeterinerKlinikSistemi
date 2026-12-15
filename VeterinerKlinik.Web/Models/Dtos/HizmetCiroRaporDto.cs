namespace VeterinerKlinik.Web.Models.Dtos;

public class HizmetCiroRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public int RandevuSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public decimal ToplamCiro { get; set; }
}
