using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Services;

namespace VeterinerKlinik.Web.Mcp;

[McpServerToolType]
public class VeterinerKlinikMcpTools
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly IRandevuService _randevuService;
    private readonly IRaporService _raporService;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VeterinerKlinikMcpTools(
        IRandevuService randevuService,
        IRaporService raporService,
        IEvcilHayvanService evcilHayvanService,
        IHizmetService hizmetService,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuService = randevuService;
        _raporService = raporService;
        _evcilHayvanService = evcilHayvanService;
        _hizmetService = hizmetService;
        _httpContextAccessor = httpContextAccessor;
    }

    private (string? UserId, bool IsAdmin, bool IsVeteriner) KullaniciBilgisiAl()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdmin = user?.IsInRole(DbInitializer.Roller.Admin) ?? false;
        var isVeteriner = user?.IsInRole(DbInitializer.Roller.Veteriner) ?? false;
        return (userId, isAdmin, isVeteriner);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih (yyyy-MM-dd) için boş olan veteriner hekimleri ve uygun randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID")] int hizmetId,
        [Description("Tarih (yyyy-MM-dd formatında, örn: 2026-12-20)")] string tarih)
    {
        if (!DateTime.TryParse(tarih, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTarih))
        {
            return JsonSerializer.Serialize(new { hata = "Geçersiz tarih formatı. Lütfen yyyy-MM-dd formatında giriniz." }, JsonOptions);
        }

        var sonuclar = await _randevuService.UygunHekimleriVeSaatleriGetirAsync(hizmetId, parsedTarih);
        if (!sonuclar.Any())
        {
            return JsonSerializer.Serialize(new { mesaj = "Seçilen hizmet ve tarih için uygun hekim veya boş saat bulunamadı." }, JsonOptions);
        }

        return JsonSerializer.Serialize(sonuclar, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının evcil hayvanının geçmiş ve yaklaşan aşılarını döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (örn: Pamuk, Cafer)")] string hayvanAdi)
    {
        var (userId, isAdmin, isVeteriner) = KullaniciBilgisiAl();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { hata = "Yetkilendirme gerekli." }, JsonOptions);
        }

        var takvim = await _raporService.HayvanAdiIleAsiTakvimiGetirAsync(hayvanAdi, userId, isAdmin, isVeteriner);
        if (takvim is null)
        {
            return JsonSerializer.Serialize(new { hata = $"Size ait '{hayvanAdi}' isimli bir evcil hayvan bulunamadı." }, JsonOptions);
        }

        return JsonSerializer.Serialize(takvim, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Giriş yapmış kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; hekim müsaitliği veya başka randevu ile çakışma varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan ID")] int evcilHayvanId,
        [Description("Hizmet ID")] int hizmetId,
        [Description("Veteriner hekim ID")] int veterinerId,
        [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm formatında, örn: 2026-12-21 10:00)")] string tarihSaat)
    {
        var (userId, isAdmin, _) = KullaniciBilgisiAl();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { hata = "Yetkilendirme gerekli." }, JsonOptions);
        }

        if (!DateTime.TryParse(tarihSaat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTarihSaat))
        {
            return JsonSerializer.Serialize(new { hata = "Geçersiz tarih/saat formatı. Lütfen yyyy-MM-dd HH:mm formatında giriniz." }, JsonOptions);
        }

        var (basarili, hata, randevu) = await _randevuService.OlusturAsync(
            evcilHayvanId,
            hizmetId,
            veterinerId,
            parsedTarihSaat,
            userId,
            isAdmin);

        if (!basarili || randevu is null)
        {
            return JsonSerializer.Serialize(new { basarili = false, neden = hata }, JsonOptions);
        }

        return JsonSerializer.Serialize(new
        {
            basarili = true,
            mesaj = "Randevu 'Bekliyor' durumunda oluşturuldu.",
            randevuId = randevu.Id,
            baslangic = randevu.BaslangicTarihi.ToString("yyyy-MM-dd HH:mm"),
            sureDakika = randevu.SureDakika,
            ucret = randevu.Ucret,
            durum = randevu.Durum.ToString()
        }, JsonOptions);
    }

    [McpServerTool(Name = "hizmetler_ve_hayvanlarim")]
    [Description("Kullanıcının kendi evcil hayvanlarını ve kliniklerde sunulan hizmetleri (ID bilgileriyle) listeler.")]
    public async Task<string> HizmetlerVeHayvanlarim()
    {
        var (userId, isAdmin, isVeteriner) = KullaniciBilgisiAl();
        if (string.IsNullOrEmpty(userId))
        {
            return JsonSerializer.Serialize(new { hata = "Yetkilendirme gerekli." }, JsonOptions);
        }

        var hayvanlar = isAdmin
            ? await _evcilHayvanService.TumHayvanlariGetirAsync()
            : isVeteriner
                ? await _evcilHayvanService.VeterinerinHastalariniGetirAsync(userId)
                : await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(userId);

        var hizmetler = await _hizmetService.TumHizmetleriGetirAsync();

        return JsonSerializer.Serialize(new
        {
            evcilHayvanlar = hayvanlar.Select(h => new { h.Id, h.Ad, h.Tur, h.Irk }),
            hizmetler = hizmetler.Select(hz => new
            {
                hz.Id,
                hz.Ad,
                Klinik = hz.Klinik?.Ad,
                hz.SureDakika,
                hz.Ucret
            })
        }, JsonOptions);
    }
}
