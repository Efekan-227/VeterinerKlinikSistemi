using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Dtos;
using VeterinerKlinik.Web.Models.ViewModels;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Controllers.Api;

[ApiController]
[Route("api")]
public class KlinikApiController : ControllerBase
{
    private readonly IRaporService _raporService;
    private readonly IRandevuService _randevuService;
    private readonly IVeterinerService _veterinerService;

    public KlinikApiController(
        IRaporService raporService,
        IRandevuService randevuService,
        IVeterinerService veterinerService)
    {
        _raporService = raporService;
        _randevuService = randevuService;
        _veterinerService = veterinerService;
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsAdmin => User.IsInRole(DbInitializer.Roller.Admin);
    private bool IsVeteriner => User.IsInRole(DbInitializer.Roller.Veteriner);

    [HttpGet("veterinerler")]
    [ProducesResponseType(typeof(List<VeterinerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VeterinerDto>>> GetVeterinerler(
        [FromQuery] int? klinikId = null,
        [FromQuery] string? uzmanlik = null)
    {
        var sonuc = await _raporService.VeterinerleriFiltreliGetirAsync(klinikId, uzmanlik);
        return Ok(sonuc);
    }

    [HttpGet("uygun-hekimler")]
    [ProducesResponseType(typeof(List<UygunHekimSaatDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<UygunHekimSaatDto>>> GetUygunHekimler(
        [FromQuery] int hizmetId,
        [FromQuery] DateTime? tarih = null)
    {
        if (hizmetId <= 0)
        {
            return BadRequest(new { hata = "Geçerli bir hizmetId parametresi gereklidir." });
        }

        var hedefTarih = tarih ?? DateTime.Today;
        var sonuc = await _randevuService.UygunHekimleriVeSaatleriGetirAsync(hizmetId, hedefTarih);
        return Ok(sonuc);
    }

    [HttpGet("evcil-hayvanlar/{id:int}/asilar")]
    [Authorize]
    [ProducesResponseType(typeof(AsiTakvimiDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AsiTakvimiDto>> GetEvcilHayvanAsilari(int id)
    {
        if (string.IsNullOrEmpty(KullaniciId))
        {
            return Unauthorized();
        }

        var (bulundu, yetkili, takvim) = await _raporService.EvcilHayvanAsiTakvimiGetirAsync(
            id, KullaniciId, IsAdmin, IsVeteriner);

        if (!bulundu)
        {
            return NotFound(new { hata = "Evcil hayvan bulunamadı." });
        }

        if (!yetkili)
        {
            return Forbid();
        }

        return Ok(takvim);
    }

    [HttpGet("raporlar/hizmet-ciro")]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Veteriner}")]
    [ProducesResponseType(typeof(List<HizmetCiroRaporDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HizmetCiroRaporDto>>> GetHizmetCiroRaporu([FromQuery] int? klinikId = null)
    {
        if (!IsAdmin && IsVeteriner)
        {
            var veterinerler = await _veterinerService.TumVeterinerleriGetirAsync();
            var vet = veterinerler.FirstOrDefault(v => v.ApplicationUserId == KullaniciId);
            if (vet is null)
            {
                return Forbid();
            }
            klinikId = vet.KlinikId;
        }

        var rapor = await _raporService.HizmetCiroRaporuGetirAsync(klinikId);
        return Ok(rapor);
    }

    [HttpPost("randevular")]
    [Authorize(Roles = $"{DbInitializer.Roller.Admin},{DbInitializer.Roller.Uye}")]
    [ProducesResponseType(typeof(RandevuDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RandevuDto>> PostRandevu([FromBody] RandevuOlusturApiDto model)
    {
        if (!ModelState.IsValid || string.IsNullOrEmpty(KullaniciId))
        {
            return BadRequest(ModelState);
        }

        var (basarili, hata, randevu) = await _randevuService.OlusturAsync(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            model.BaslangicTarihi,
            KullaniciId,
            IsAdmin);

        if (!basarili || randevu is null)
        {
            return BadRequest(new { hata });
        }

        var detay = await _randevuService.IdIleGetirAsync(randevu.Id);
        var dto = new RandevuDto
        {
            Id = randevu.Id,
            EvcilHayvanAdi = detay?.EvcilHayvan?.Ad ?? string.Empty,
            HizmetAdi = detay?.Hizmet?.Ad ?? string.Empty,
            VeterinerAdSoyad = detay?.Veteriner?.AdSoyad ?? string.Empty,
            BaslangicTarihi = randevu.BaslangicTarihi,
            SureDakika = randevu.SureDakika,
            Ucret = randevu.Ucret,
            Durum = randevu.Durum.ToString()
        };

        return CreatedAtAction(nameof(PostRandevu), new { id = dto.Id }, dto);
    }
}
