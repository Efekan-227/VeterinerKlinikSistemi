using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class HomeIndexViewModel
{
    public int KlinikSayisi { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public List<Klinik> Klinikler { get; set; } = new();
    public List<Hizmet> Hizmetler { get; set; } = new();
}
