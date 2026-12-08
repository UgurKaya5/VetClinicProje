using Microsoft.AspNetCore.Identity;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels.Account;

namespace VetKlinik.Web.Services;

/// <summary>
/// Üye kayıt iş kurallarını yürüten servis.
/// </summary>
public class AccountService : IAccountService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AccountService(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    /// <inheritdoc />
    public async Task<Sonuc<AppUser>> KayitOlAsync(KayitViewModel model)
    {
        var eposta = model.Eposta.Trim();
        var mevcut = await _userManager.FindByEmailAsync(eposta);
        if (mevcut is not null)
        {
            return Sonuc<AppUser>.Basarisiz("Bu e-posta adresiyle kayıtlı bir hesap zaten mevcut.");
        }

        var telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        var kullanici = new AppUser
        {
            UserName = eposta,
            Email = eposta,
            AdSoyad = model.AdSoyad.Trim(),
            Telefon = telefon,
            PhoneNumber = telefon,
            EmailConfirmed = true
        };

        var olusturma = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (!olusturma.Succeeded)
        {
            var hataMesaji = string.Join(" ", olusturma.Errors.Select(HataTurkcelestir));
            return Sonuc<AppUser>.Basarisiz(hataMesaji);
        }

        if (!await _roleManager.RoleExistsAsync(Roller.Uye))
        {
            await _roleManager.CreateAsync(new IdentityRole(Roller.Uye));
        }

        var rolSonuc = await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
        if (!rolSonuc.Succeeded)
        {
            await _userManager.DeleteAsync(kullanici);
            return Sonuc<AppUser>.Basarisiz("Kullanıcıya üye rolü atanırken bir sorun oluştu.");
        }

        return Sonuc<AppUser>.Basari(kullanici);
    }

    private static string HataTurkcelestir(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.DuplicateEmail) => "Bu e-posta adresi zaten kullanılıyor.",
        nameof(IdentityErrorDescriber.DuplicateUserName) => "Bu e-posta adresi zaten kullanılıyor.",
        nameof(IdentityErrorDescriber.PasswordTooShort) => "Şifre en az 3 karakter olmalıdır.",
        nameof(IdentityErrorDescriber.InvalidEmail) => "Geçerli bir e-posta adresi giriniz.",
        _ => error.Description
    };
}
