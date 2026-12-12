using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VeterinerKlinik.Web.Models.ViewModels;

public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.05, 200, ErrorMessage = "Kilo 0.05 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
    public IFormFile? Fotograf { get; set; }

    public string? MevcutFotografUrl { get; set; }
}
