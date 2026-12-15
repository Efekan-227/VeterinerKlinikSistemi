using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinik.Web.Models.Dtos;

public class RandevuOlusturApiDto
{
    [Required]
    public int EvcilHayvanId { get; set; }

    [Required]
    public int HizmetId { get; set; }

    [Required]
    public int VeterinerId { get; set; }

    [Required]
    public DateTime BaslangicTarihi { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public DateTime BaslangicTarihi { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
}
