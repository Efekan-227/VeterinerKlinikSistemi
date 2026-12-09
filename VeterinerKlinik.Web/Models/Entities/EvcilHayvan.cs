using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VeterinerKlinik.Web.Models.Entities;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    public DateTime DogumTarihi { get; set; }

    [Range(0.05, 200, ErrorMessage = "Kilo geçerli bir aralıkta olmalıdır.")]
    [Column(TypeName = "decimal(6,2)")]
    public decimal Kilo { get; set; }

    [StringLength(300)]
    public string? FotografUrl { get; set; }

    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
