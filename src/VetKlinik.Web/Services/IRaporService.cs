using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

/// <summary>
/// Yönetici raporları için LINQ gruplama ve ciro hesaplama servis sözleşmesi.
/// </summary>
public interface IRaporService
{
    /// <summary>
    /// Belirtilen tarih aralığındaki Onaylandi ve Tamamlandi randevuları hizmet bazında gruplayıp sayı ve ciro raporu döner.
    /// </summary>
    Task<Sonuc<HizmetRaporuDto>> HizmetRaporuGetirAsync(
        DateOnly? baslangic = null,
        DateOnly? bitis = null,
        CancellationToken cancellationToken = default);
}
