using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Kullanıcının MCP sunucusuna Bearer token ile erişmek için ürettiği kişisel anahtar.
/// Veritabanında düz anahtar değil yalnızca SHA-256 hash değeri tutulur.
/// </summary>
public class McpErisimAnahtari
{
    public int Id { get; set; }

    public string KullaniciId { get; set; } = string.Empty;

    public AppUser Kullanici { get; set; } = null!;

    [MaxLength(100)]
    public string Ad { get; set; } = string.Empty;

    [MaxLength(128)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime OlusturmaTarihi { get; set; }

    public DateTime? SonKullanma { get; set; }

    public bool IptalEdildi { get; set; }
}
