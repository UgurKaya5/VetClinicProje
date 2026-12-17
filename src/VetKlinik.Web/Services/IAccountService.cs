using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels;
using VetKlinik.Web.ViewModels.Account;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Üye kayıt, profil güncelleme, şifre değiştirme ve yönetici üye listesi işlemlerini yürüten servis sözleşmesi.
/// </summary>
public interface IAccountService
{
    /// <summary>
    /// Yeni bir üye hesabı oluşturur ve kullanıcıya otomatik olarak Uye rolünü atar.
    /// </summary>
    Task<Sonuc<AppUser>> KayitOlAsync(KayitViewModel model);

    /// <summary>
    /// Kullanıcının pasif durumdaki bir veteriner profiline bağlı olup olmadığını döner.
    /// </summary>
    Task<bool> PasifVeterinerMiAsync(string kullaniciId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Oturumdaki kullanıcının profil bilgilerini getirir.
    /// </summary>
    Task<ProfilBilgiFormViewModel?> ProfilBilgisiGetirAsync(string kullaniciId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Oturumdaki kullanıcının ad-soyad ve telefon bilgisini günceller.
    /// </summary>
    Task<Sonuc<bool>> ProfilGuncelleAsync(string kullaniciId, ProfilBilgiFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Oturumdaki kullanıcının şifresini mevcut şifre doğrulamasıyla günceller.
    /// </summary>
    Task<Sonuc<bool>> SifreDegistirAsync(string kullaniciId, SifreDegistirFormViewModel model);

    /// <summary>
    /// Admin paneli için kayıtlı üyeleri (Uye rolü) hayvan ve randevu sayılarıyla listeler.
    /// </summary>
    Task<IReadOnlyList<AdminUyeSatirViewModel>> AdminUyeListeleAsync(string? arama = null, CancellationToken cancellationToken = default);
}
