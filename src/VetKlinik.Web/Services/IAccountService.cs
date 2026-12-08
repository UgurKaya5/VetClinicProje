using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels.Account;

namespace VetKlinik.Web.Services;

/// <summary>
/// Üye kayıt ve hesap işlemlerini yürüten servis sözleşmesi.
/// </summary>
public interface IAccountService
{
    /// <summary>
    /// Yeni bir üye hesabı oluşturur ve kullanıcıya otomatik olarak Uye rolünü atar.
    /// </summary>
    Task<Sonuc<AppUser>> KayitOlAsync(KayitViewModel model);
}
