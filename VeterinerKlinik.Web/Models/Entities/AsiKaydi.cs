using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Entities;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Klinik (Opsiyonel)")]
    public int? KlinikId { get; set; }
    public Klinik? Klinik { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime YapildigiTarih { get; set; }

    [DataType(DataType.Date)]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(500)]
    public string? Notlar { get; set; }
}
