using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

/// <summary>
/// Randevu oluşturma, çakışma doğrulama, durum geçişleri ve yetki kurallarını yürüten servis sözleşmesi.
/// </summary>
public interface IRandevuService
{
    /// <summary>
    /// Yeni bir randevu oluşturur. Sahiplik, çalışma saati, müsaitlik ve çakışma kurallarının tamamını doğrular.
    /// </summary>
    Task<Sonuc<RandevuDto>> OlusturAsync(
        RandevuOlusturIstegi istek,
        string kullaniciId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Bekleyen bir randevuyu onaylar (yalnızca ilgili veteriner hekim veya Admin).
    /// </summary>
    Task<Sonuc<RandevuDto>> OnaylaAsync(
        int randevuId,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Bekleyen bir randevuyu zorunlu ret nedeni ile reddeder (yalnızca ilgili veteriner hekim veya Admin).
    /// </summary>
    Task<Sonuc<RandevuDto>> ReddetAsync(
        int randevuId,
        string redNedeni,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Üyenin kendi hayvanına ait gelecekteki bekleyen veya onaylı randevusunu iptal eder.
    /// </summary>
    Task<Sonuc<RandevuDto>> IptalEtAsync(
        int randevuId,
        string kullaniciId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Başlangıç saati geçmiş onaylı bir randevuyu muayene notuyla tamamlar (ilgili veteriner hekim veya Admin).
    /// </summary>
    Task<Sonuc<RandevuDto>> TamamlaAsync(
        int randevuId,
        MuayeneNotuIstegi notIstegi,
        bool adminMi,
        int? veterinerId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Yönetici tarafından bekleyen veya onaylı bir randevunun tarih, hekim veya hizmet bilgisini çakışma kontrolüyle günceller.
    /// </summary>
    Task<Sonuc<RandevuDto>> GuncelleAsync(
        RandevuGuncelleIstegi istek,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Yönetici tarafından bir randevu kaydını siler.
    /// </summary>
    Task<Sonuc<bool>> SilAsync(int randevuId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yetki ve sahiplik kontrolü yaparak tek bir randevunun detayını döner; erişim yoksa null döner.
    /// </summary>
    Task<RandevuDto?> DetayGetirAsync(
        int randevuId,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Oturumdaki üyenin sahip olduğu tüm evcil hayvanlara ait randevuları listeler.
    /// </summary>
    Task<IReadOnlyList<RandevuDto>> UyeninRandevulariAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirtilen veteriner hekime ait randevuları başlangıç tarihine göre sıralı listeler.
    /// </summary>
    Task<IReadOnlyList<RandevuDto>> VeterinerinRandevulariAsync(
        int veterinerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Yönetici paneli için isteğe bağlı süzme ölçütleriyle tüm randevuları listeler.
    /// </summary>
    Task<IReadOnlyList<RandevuDto>> AdminListeleAsync(
        RandevuFiltreIstegi? filtre = null,
        CancellationToken cancellationToken = default);
}
