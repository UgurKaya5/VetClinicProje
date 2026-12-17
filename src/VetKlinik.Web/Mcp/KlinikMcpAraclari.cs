using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol.Server;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

/// <summary>
/// PatiCan Veteriner Kliniği için MCP (Model Context Protocol) araçlarını yayınlar.
/// Tüm araçlar mevcut servis katmanını çağırır ve kimliği Bearer token ile doğrulanmış kullanıcının verisiyle sınırlıdır.
/// </summary>
[McpServerToolType]
public class KlinikMcpAraclari
{
    private static readonly CultureInfo TrKultur = new("tr-TR");

    private readonly ICurrentUserService _currentUser;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly IMusaitlikService _musaitlikService;
    private readonly IAsiService _asiService;
    private readonly IRandevuService _randevuService;

    public KlinikMcpAraclari(
        ICurrentUserService currentUser,
        IEvcilHayvanService evcilHayvanService,
        IHizmetService hizmetService,
        IMusaitlikService musaitlikService,
        IAsiService asiService,
        IRandevuService randevuService)
    {
        _currentUser = currentUser;
        _evcilHayvanService = evcilHayvanService;
        _hizmetService = hizmetService;
        _musaitlikService = musaitlikService;
        _asiService = asiService;
        _randevuService = randevuService;
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Oturumdaki kullanıcının kendi evcil hayvanlarını listeler.")]
    public async Task<IReadOnlyList<McpHayvanDto>> HayvanlarimAsync(CancellationToken cancellationToken = default)
    {
        var kullaniciId = KullaniciIdDogrula();
        var hayvanlar = await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(kullaniciId, cancellationToken);

        return hayvanlar
            .Select(h => new McpHayvanDto(
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                h.DogumTarihi,
                h.Kilo,
                h.AsiSayisi,
                h.RandevuSayisi))
            .ToList();
    }

    [McpServerTool(Name = "hizmetler")]
    [Description("Kliniğin aktif hizmetlerini süre ve ücret bilgileriyle birlikte listeler.")]
    public async Task<IReadOnlyList<McpHizmetDto>> HizmetlerAsync(CancellationToken cancellationToken = default)
    {
        KullaniciIdDogrula();
        var tumHizmetler = await _hizmetService.TumunuGetirAsync(cancellationToken);

        return tumHizmetler
            .Where(h => h.Aktif)
            .Select(h => new McpHizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToList();
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ve tarih (YYYY-AA-GG) için uygun veteriner hekimleri ve boş randevu saatlerini döner.")]
    public async Task<McpUygunSaatlerYaniti> UygunSaatlerAsync(
        [Description("Hizmet kimliği (hizmetler aracından alınabilir).")] int hizmetId,
        [Description("Randevu tarihi, YYYY-AA-GG biçiminde (ör. 2026-12-21).")] string tarih,
        CancellationToken cancellationToken = default)
    {
        KullaniciIdDogrula();

        if (!DateOnly.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var seciliTarih))
        {
            return new McpUygunSaatlerYaniti(false, "Tarih biçimi geçersiz. Lütfen YYYY-AA-GG biçiminde girin (ör. 2026-12-21).", null);
        }

        var sonuc = await _musaitlikService.UygunSaatlerAsync(hizmetId, seciliTarih, cancellationToken: cancellationToken);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            return new McpUygunSaatlerYaniti(false, sonuc.Hata ?? "Uygun saatler hesaplanamadı.", null);
        }

        var mesaj = sonuc.Veri.KlinikKapaliMi
            ? "Klinik bu tarihte kapalıdır."
            : $"{sonuc.Veri.Hekimler.Count} uygun hekim bulundu.";

        return new McpUygunSaatlerYaniti(true, mesaj, sonuc.Veri);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının kendi evcil hayvanının adına göre geçmiş ve yaklaşan aşı takvimini getirir.")]
    public async Task<McpAsiTakvimiYaniti> AsiTakvimiAsync(
        [Description("Kullanıcının kendi evcil hayvanının adı (ör. Pamuk).")] string hayvanAdi,
        CancellationToken cancellationToken = default)
    {
        var kullaniciId = KullaniciIdDogrula();
        var hayvan = await KullanicininHayvaniniAdIleBulAsync(kullaniciId, hayvanAdi, cancellationToken);
        if (hayvan is null)
        {
            return new McpAsiTakvimiYaniti(false, "Evcil hayvan bulunamadı.", null);
        }

        var sonuc = await _asiService.TakvimGetirAsync(
            hayvan.Id,
            kullaniciId,
            adminMi: false,
            veterinerId: null,
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            return new McpAsiTakvimiYaniti(false, sonuc.Hata ?? "Aşı takvimi getirilemedi.", null);
        }

        return new McpAsiTakvimiYaniti(true, $"{hayvan.Ad} için aşı takvimi getirildi.", sonuc.Veri);
    }

    [McpServerTool(Name = "randevularim")]
    [Description("Oturumdaki kullanıcının kendi evcil hayvanlarına ait tüm randevuları listeler.")]
    public async Task<IReadOnlyList<RandevuDto>> RandevularimAsync(CancellationToken cancellationToken = default)
    {
        var kullaniciId = KullaniciIdDogrula();
        return await _randevuService.UyeninRandevulariAsync(kullaniciId, cancellationToken);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının kendi evcil hayvanı için çakışma doğrulaması yaparak Bekliyor durumunda yeni randevu oluşturur.")]
    public async Task<McpRandevuOlusturYaniti> RandevuOlusturAsync(
        [Description("Kullanıcının kendi evcil hayvanının adı (ör. Pamuk).")] string hayvanAdi,
        [Description("Hizmet kimliği (hizmetler aracından alınabilir).")] int hizmetId,
        [Description("Veteriner hekim kimliği (uygun_saatler aracından alınabilir).")] int veterinerId,
        [Description("Randevu başlangıç tarih ve saati (YYYY-AA-GG SS:DD veya YYYY-AA-GGTHH:mm).")] string tarihSaat,
        [Description("İsteğe bağlı randevu notu.")] string? notlar = null,
        CancellationToken cancellationToken = default)
    {
        var kullaniciId = KullaniciIdDogrula();
        var hayvan = await KullanicininHayvaniniAdIleBulAsync(kullaniciId, hayvanAdi, cancellationToken);
        if (hayvan is null)
        {
            return new McpRandevuOlusturYaniti(false, "Evcil hayvan bulunamadı.", null);
        }

        if (!TarihSaatCozumle(tarihSaat, out var baslangic))
        {
            return new McpRandevuOlusturYaniti(
                false,
                "Tarih-saat biçimi geçersiz. Lütfen 'YYYY-AA-GG SS:DD' veya 'YYYY-AA-GGTHH:mm' biçiminde girin.",
                null);
        }

        var istek = new RandevuOlusturIstegi(hayvan.Id, hizmetId, veterinerId, baslangic, notlar);
        var sonuc = await _randevuService.OlusturAsync(istek, kullaniciId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            return new McpRandevuOlusturYaniti(false, sonuc.Hata ?? "Randevu oluşturulamadı.", null);
        }

        return new McpRandevuOlusturYaniti(
            true,
            $"{sonuc.Veri.HayvanAdi} için {sonuc.Veri.Baslangic:dd.MM.yyyy HH:mm} tarihli randevu Bekliyor durumunda oluşturuldu.",
            sonuc.Veri);
    }

    private string KullaniciIdDogrula()
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            throw new UnauthorizedAccessException("MCP aracını çağırmak için geçerli Bearer token gereklidir.");
        }

        return kullaniciId;
    }

    private async Task<VetKlinik.Web.ViewModels.EvcilHayvanListeItemViewModel?> KullanicininHayvaniniAdIleBulAsync(
        string kullaniciId,
        string hayvanAdi,
        CancellationToken cancellationToken)
    {
        var aranan = hayvanAdi?.Trim();
        if (string.IsNullOrWhiteSpace(aranan))
        {
            return null;
        }

        var hayvanlar = await _evcilHayvanService.KullanicininHayvanlariniGetirAsync(kullaniciId, cancellationToken);
        return hayvanlar.FirstOrDefault(h =>
            TrKultur.CompareInfo.Compare(h.Ad.Trim(), aranan, CompareOptions.IgnoreCase) == 0);
    }

    private static bool TarihSaatCozumle(string? metin, out DateTime sonuc)
    {
        sonuc = default;
        if (string.IsNullOrWhiteSpace(metin))
        {
            return false;
        }

        string[] bicimler =
        [
            "yyyy-MM-dd HH:mm",
            "yyyy-MM-ddTHH:mm",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss"
        ];

        return DateTime.TryParseExact(
            metin.Trim(),
            bicimler,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out sonuc);
    }
}
