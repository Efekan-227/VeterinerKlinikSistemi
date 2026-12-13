namespace VeterinerKlinik.Web.Models.ViewModels;

public class UygunHekimSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlanlari { get; set; } = string.Empty;
    public string KlinikAdi { get; set; } = string.Empty;
    public List<string> UygunSaatler { get; set; } = new();
}
