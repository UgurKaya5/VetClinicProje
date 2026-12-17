using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Yeni MCP erişim anahtarı oluşturma formu modeli.
/// </summary>
public class McpAnahtarOlusturViewModel
{
    [Required(ErrorMessage = "Anahtar adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Anahtar adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Anahtar Adı")]
    public string Ad { get; set; } = string.Empty;

    [Range(1, 365, ErrorMessage = "Geçerlilik süresi 1 ile 365 gün arasında olmalıdır.")]
    [Display(Name = "Geçerlilik Süresi")]
    public int? GecerlilikGun { get; set; }
}

/// <summary>
/// Profil / MCP Erişimi sayfası görünüm modeli.
/// </summary>
public class McpErisimiSayfaViewModel
{
    public McpAnahtarOlusturViewModel Form { get; set; } = new();

    public IReadOnlyList<McpAnahtarOzetDto> Anahtarlar { get; set; } = [];

    public string? YeniOlusturulanAnahtar { get; set; }

    public string? YeniOlusturulanAd { get; set; }

    public string McpUcNoktaAdresi { get; set; } = string.Empty;
}
