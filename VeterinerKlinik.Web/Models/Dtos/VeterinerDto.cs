namespace VeterinerKlinik.Web.Models.Dtos;

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlanlari { get; set; } = string.Empty;
    public int KlinikId { get; set; }
    public string KlinikAdi { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = new();
}
