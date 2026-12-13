using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

/// <summary>
/// Seçilen hizmet ve tarih için uygun randevu saatlerini hesaplayan servis sözleşmesi.
/// </summary>
public interface IMusaitlikService
{
    /// <summary>
    /// Belirtilen hizmet ve tarih için uygun hekimleri ve 15 dakikalık adımlarla boş başlangıç saatlerini hesaplar.
    /// </summary>
    Task<Sonuc<GunlukMusaitlikDto>> UygunSaatlerAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Belirtilen hekim ve hizmet için aynı gün içinde hedeflenen saate en yakın boş başlangıç saatini bulur.
    /// </summary>
    Task<string?> EnYakinBosSaatBulAsync(
        int veterinerId,
        int hizmetId,
        DateTime hedefBaslangic,
        DateTime? simdi = null,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default);
}
