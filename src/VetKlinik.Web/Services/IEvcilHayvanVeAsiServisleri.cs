using VetKlinik.Web.Dtos;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Services;

/// <summary>
/// Üye ve Admin için evcil hayvan CRUD, fotoğraf doğrulama ve sahiplik kontrolü servis sözleşmesi.
/// </summary>
public interface IEvcilHayvanService
{
    /// <summary>
    /// Belirtilen üyeye ait evcil hayvanları listeler (yalnızca SahipId == kullaniciId).
    /// </summary>
    Task<List<EvcilHayvanListeItemViewModel>> KullanicininHayvanlariniGetirAsync(string kullaniciId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Admin paneli için tüm evcil hayvanları sahipleriyle birlikte listeler.
    /// </summary>
    Task<List<EvcilHayvanListeItemViewModel>> TumHayvanlariGetirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sahiplik (veya Admin/yetkili Veteriner) kontrolünden geçirerek hayvan detayını aşı ve randevularıyla getirir.
    /// </summary>
    Task<EvcilHayvanDetayViewModel?> DetayGetirAsync(int id, string kullaniciId, bool adminMi = false, int? veterinerId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Düzenleme veya silme onay ekranı için sahiplik kontrollü form modelini getirir; yetkisizse null döner.
    /// </summary>
    Task<EvcilHayvanFormViewModel?> FormGetirAsync(int id, string kullaniciId, bool adminMi = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Oturumdaki üye adına yeni evcil hayvan oluşturur (SahipId parametreden alınır).
    /// </summary>
    Task<Sonuc<int>> OlusturAsync(EvcilHayvanFormViewModel model, string kullaniciId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Evcil hayvanı sahiplik kontrolü yaparak günceller. Başkasının kaydı için yetkisiz sonucu döner.
    /// </summary>
    Task<Sonuc<bool>> GuncelleAsync(EvcilHayvanFormViewModel model, string kullaniciId, bool adminMi = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Evcil hayvanı sahiplik ve bağlı randevu kontrolüyle siler.
    /// </summary>
    Task<Sonuc<bool>> SilAsync(int id, string kullaniciId, bool adminMi = false, CancellationToken cancellationToken = default);
}

/// <summary>
/// Aşı kayıtları CRUD ve geçmiş/yaklaşan aşı takvimi servis sözleşmesi.
/// </summary>
public interface IAsiService
{
    /// <summary>
    /// Bir evcil hayvanın aşı takvimini (Gecmis ve Yaklasan) rol ve sahiplik kontrolüyle döner.
    /// </summary>
    Task<Sonuc<AsiTakvimiDto>> TakvimGetirAsync(int hayvanId, string kullaniciId, bool adminMi = false, int? veterinerId = null, DateOnly? bugun = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Düzenleme veya silme için tek bir aşı kaydını yetki kontrolüyle getirir.
    /// </summary>
    Task<AsiFormViewModel?> GetirAsync(int asiId, string kullaniciId, bool adminMi = false, int? veterinerId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yetkili veteriner veya admin tarafından yeni aşı kaydı ekler.
    /// </summary>
    Task<Sonuc<int>> EkleAsync(AsiFormViewModel model, string kullaniciId, bool adminMi = false, int? veterinerId = null, DateOnly? bugun = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yetkili veteriner veya admin tarafından mevcut aşı kaydını günceller.
    /// </summary>
    Task<Sonuc<bool>> GuncelleAsync(AsiFormViewModel model, string kullaniciId, bool adminMi = false, int? veterinerId = null, DateOnly? bugun = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Yetkili veteriner veya admin tarafından aşı kaydını siler.
    /// </summary>
    Task<Sonuc<bool>> SilAsync(int asiId, string kullaniciId, bool adminMi = false, int? veterinerId = null, CancellationToken cancellationToken = default);
}
