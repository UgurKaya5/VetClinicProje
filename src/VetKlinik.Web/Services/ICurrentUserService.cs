namespace VetKlinik.Web.Services;

/// <summary>
/// Oturumdaki kullanıcının kimlik, rol ve (varsa) veteriner profil bilgisini sağlar.
/// Sahiplik kontrolleri her zaman bu servis üzerinden yapılır.
/// </summary>
public interface ICurrentUserService
{
    /// <summary>
    /// Oturumdaki kullanıcının benzersiz kimliği; giriş yapılmamışsa null.
    /// </summary>
    string? KullaniciId { get; }

    /// <summary>
    /// Oturumdaki kullanıcının e-posta adresi.
    /// </summary>
    string? Eposta { get; }

    /// <summary>
    /// Kullanıcının kimliği doğrulanmış mı bilgisi.
    /// </summary>
    bool GirisYaptiMi { get; }

    /// <summary>
    /// Kullanıcının Admin rolünde olup olmadığını döner.
    /// </summary>
    bool AdminMi { get; }

    /// <summary>
    /// Kullanıcının Veteriner rolünde olup olmadığını döner.
    /// </summary>
    bool VeterinerMi { get; }

    /// <summary>
    /// Kullanıcının Uye rolünde olup olmadığını döner.
    /// </summary>
    bool UyeMi { get; }

    /// <summary>
    /// Kullanıcının belirtilen role sahip olup olmadığını kontrol eder.
    /// </summary>
    bool RoldeMi(string rol);

    /// <summary>
    /// Oturumdaki kullanıcıya bağlı bir Veteriner kaydı varsa kimliğini döner.
    /// </summary>
    Task<int?> VeterinerIdGetirAsync(CancellationToken cancellationToken = default);
}
