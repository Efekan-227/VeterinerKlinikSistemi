using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [Display(Name = "Randevu Saati")]
    public TimeSpan Saat { get; set; } = new TimeSpan(10, 0, 0);
}
