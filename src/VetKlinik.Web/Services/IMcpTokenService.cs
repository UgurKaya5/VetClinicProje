using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

/// <summary>
/// Kullanıcıya özel MCP Bearer erişim anahtarlarını üreten, SHA-256 hash ile saklayan ve doğrulayan servis sözleşmesi.
/// </summary>
public interface IMcpTokenService
{
    /// <summary>
    /// Belirtilen kullanıcı için yeni bir MCP erişim anahtarı üretir; düz anahtarı yalnızca bu çağrıda döner.
    /// </summary>
    Task<Sonuc<McpAnahtarOlusturulduDto>> OlusturAsync(
        string kullaniciId,
        string ad,
        int? gecerlilikGun = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Kullanıcının tüm MCP erişim anahtarlarını (düz değer olmadan) listeler.
    /// </summary>
    Task<IReadOnlyList<McpAnahtarOzetDto>> ListeleAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sahiplik kontrolü yaparak kullanıcının bir MCP erişim anahtarını iptal eder.
    /// </summary>
    Task<Sonuc<bool>> IptalEtAsync(
        int anahtarId,
        string kullaniciId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gelen Bearer token'ı SHA-256 hash ile eşleştirir, iptal/süre kontrolünü yapar ve kullanıcı + rol bilgilerini döner.
    /// </summary>
    Task<McpDogrulanmisKullaniciDto?> DogrulaAsync(
        string duzAnahtar,
        CancellationToken cancellationToken = default);
}
