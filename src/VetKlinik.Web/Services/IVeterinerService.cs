using VetKlinik.Web.Dtos;
using VetKlinik.Web.ViewModels;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Veteriner hekim CRUD, isteğe bağlı hesap bağlama, müsaitlik yönetimi ve herkese açık hekim listesi servis sözleşmesi.
/// </summary>
public interface IVeterinerService
{
    /// <summary>
    /// Admin listesi için tüm veteriner hekimleri hizmet, uzmanlık ve müsaitlik özetleriyle getirir.
    /// </summary>
    Task<List<VeterinerListeSatiriViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Oluşturma/düzenleme formları için hizmet ve uzmanlık onay kutularını doldurur.
    /// </summary>
    Task<VeterinerFormViewModel> FormHazirlaAsync(int? id = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Silme onay ekranı için tek bir veterinerin özet bilgilerini getirir.
    /// </summary>
    Task<VeterinerListeSatiriViewModel?> OzetGetirAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Detay ve müsaitlik yönetimi sayfası için hekimin tüm bilgilerini getirir.
    /// </summary>
    Task<VeterinerDetayViewModel?> DetayGetirAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yeni veteriner hekim oluşturur; e-posta ve geçici şifre verildiyse Veteriner rolünde kullanıcı hesabı açıp bağlar.
    /// </summary>
    Task<Sonuc<int>> OlusturAsync(VeterinerFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Mevcut veterinerin bilgilerini, hizmetlerini ve uzmanlık alanlarını günceller.
    /// </summary>
    Task<Sonuc<bool>> GuncelleAsync(VeterinerFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Randevusu yoksa hekimi siler; randevusu varsa veri bütünlüğü için pasife alır.
    /// </summary>
    Task<Sonuc<VeterinerSilmeSonucu>> SilVeyaPasifeAlAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hekime müsaitlik aralığı ekler (kapalı gün, klinik saatleri ve kendi aralıklarıyla çakışma kuralları doğrulanır).
    /// </summary>
    Task<Sonuc<int>> MusaitlikEkleAsync(MusaitlikEkleFormViewModel model, CancellationToken cancellationToken = default);

    /// <summary>
    /// Hekime ait bir müsaitlik aralığını siler.
    /// </summary>
    Task<Sonuc<bool>> MusaitlikSilAsync(int veterinerId, int musaitlikId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Herkese açık Hekimlerimiz sayfası ve ana sayfa için aktif hekim kartlarını getirir.
    /// </summary>
    Task<List<HekimKartViewModel>> AktifHekimleriGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ana sayfa için klinik saatleri, aktif hizmetler ve aktif hekimleri tek seferde getirir.
    /// </summary>
    Task<AnaSayfaViewModel> AnaSayfaVerisiGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// REST API için aktif veteriner hekimleri uzmanlık adı ve hizmet kimliğine göre süzerek DTO listesi döner.
    /// </summary>
    Task<IReadOnlyList<VeterinerApiDto>> ApiListeleAsync(
        string? uzmanlik = null,
        int? hizmetId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// REST API için tek bir aktif veteriner hekimin detaylı DTO karşılığını döner; yoksa null döner.
    /// </summary>
    Task<VeterinerApiDto?> ApiDetayGetirAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Veteriner silme işleminin sonucunu ve açıklamasını taşır.
/// </summary>
public sealed record VeterinerSilmeSonucu(bool PasifeAlindi, string Mesaj);
