using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Admin ana pano istatistik ve bugünün randevu özetlerini sağlayan servis sözleşmesi.
/// </summary>
public interface IAdminPanoService
{
    /// <summary>
    /// Hekim, üye, evcil hayvan, bekleyen randevu sayıları ve bugünün randevularını getirir.
    /// </summary>
    Task<AdminPanoViewModel> PanoGetirAsync(DateOnly? bugun = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Hizmet yönetimi iş kurallarını yürüten servis sözleşmesi.
/// </summary>
public interface IHizmetService
{
    /// <summary>
    /// Tüm hizmetleri ilişkili randevu sayılarıyla birlikte listeler.
    /// </summary>
    Task<List<HizmetListeSatiriViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirtilen kimlikteki hizmeti düzenleme/onay için getirir.
    /// </summary>
    Task<HizmetListeSatiriViewModel?> GetirAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// İş kurallarını doğrulayarak yeni bir hizmet oluşturur.
    /// </summary>
    Task<Sonuc<int>> OlusturAsync(HizmetFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut bir hizmeti iş kurallarına göre günceller.
    /// </summary>
    Task<Sonuc<bool>> GuncelleAsync(HizmetFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Randevusu yoksa hizmeti siler; randevusu varsa silmeyip pasife alır ve kullanıcıya açıklayıcı mesaj döner.
    /// </summary>
    Task<Sonuc<HizmetSilmeSonucu>> SilVeyaPasifeAlAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Hizmet silme işleminin sonucunu (kalıcı silindi / pasife alındı) ve mesajını taşır.
/// </summary>
public sealed record HizmetSilmeSonucu(bool PasifeAlindi, string Mesaj);

/// <summary>
/// Uzmanlık alanı yönetimi servis sözleşmesi.
/// </summary>
public interface IUzmanlikAlaniService
{
    /// <summary>
    /// Tüm uzmanlık alanlarını bağlı hekim sayısıyla listeler.
    /// </summary>
    Task<List<UzmanlikAlaniListeViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirtilen kimlikteki uzmanlık alanını getirir.
    /// </summary>
    Task<UzmanlikAlaniListeViewModel?> GetirAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Benzersizlik kontrolüyle yeni uzmanlık alanı ekler.
    /// </summary>
    Task<Sonuc<int>> OlusturAsync(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Uzmanlık alanını günceller.
    /// </summary>
    Task<Sonuc<bool>> GuncelleAsync(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Uzmanlık alanını siler.
    /// </summary>
    Task<Sonuc<bool>> SilAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Klinik haftalık çalışma saatleri yönetimi servis sözleşmesi.
/// </summary>
public interface ICalismaSaatiService
{
    /// <summary>
    /// 7 günün çalışma saatlerini Pazartesi–Pazar sırasıyla getirir.
    /// </summary>
    Task<CalismaSaatleriFormViewModel> TumunuGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 7 günlük çalışma saatlerini toplu olarak doğrular ve kaydeder (açık günlerde Kapanis > Acilis).
    /// </summary>
    Task<Sonuc<bool>> TopluGuncelleAsync(CalismaSaatleriFormViewModel model, CancellationToken cancellationToken = default);
}
