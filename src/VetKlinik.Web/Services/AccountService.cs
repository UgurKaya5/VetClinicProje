using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels;
using VetKlinik.Web.ViewModels.Account;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Üye kayıt, profil/şifre yönetimi ve yönetici üye listesi iş kurallarını yürüten servis.
/// </summary>
public class AccountService : IAccountService
{
    private static readonly CultureInfo TrKultur = new("tr-TR");

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public AccountService(
        AppDbContext db,
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _db = db;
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

    /// <inheritdoc />
    public async Task<bool> PasifVeterinerMiAsync(string kullaniciId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return false;
        }

        return await _db.Veterinerler
            .AsNoTracking()
            .AnyAsync(v => v.KullaniciId == kullaniciId && !v.Aktif, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ProfilBilgiFormViewModel?> ProfilBilgisiGetirAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        var kullanici = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == kullaniciId)
            .Select(u => new ProfilBilgiFormViewModel
            {
                Eposta = u.Email ?? u.UserName ?? string.Empty,
                AdSoyad = u.AdSoyad,
                Telefon = u.Telefon ?? u.PhoneNumber
            })
            .FirstOrDefaultAsync(cancellationToken);

        return kullanici;
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> ProfilGuncelleAsync(
        string kullaniciId,
        ProfilBilgiFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var temizAd = model.AdSoyad?.Trim() ?? string.Empty;
        if (temizAd.Length < 2 || temizAd.Length > 120)
        {
            return Sonuc<bool>.Basarisiz("Ad soyad 2 ile 120 karakter arasında olmalıdır.");
        }

        var temizTelefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        if (temizTelefon is not null && temizTelefon.Length > 25)
        {
            return Sonuc<bool>.Basarisiz("Telefon numarası en fazla 25 karakter olabilir.");
        }

        var kullanici = await _userManager.FindByIdAsync(kullaniciId);
        if (kullanici is null)
        {
            return Sonuc<bool>.Basarisiz("Kullanıcı bulunamadı.");
        }

        kullanici.AdSoyad = temizAd;
        kullanici.Telefon = temizTelefon;
        kullanici.PhoneNumber = temizTelefon;

        var guncelle = await _userManager.UpdateAsync(kullanici);
        if (!guncelle.Succeeded)
        {
            var hataMesaji = string.Join(" ", guncelle.Errors.Select(HataTurkcelestir));
            return Sonuc<bool>.Basarisiz(hataMesaji);
        }

        var bagliVeteriner = await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId, cancellationToken);
        if (bagliVeteriner is not null)
        {
            bagliVeteriner.Telefon = temizTelefon;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> SifreDegistirAsync(string kullaniciId, SifreDegistirFormViewModel model)
    {
        var kullanici = await _userManager.FindByIdAsync(kullaniciId);
        if (kullanici is null)
        {
            return Sonuc<bool>.Basarisiz("Kullanıcı bulunamadı.");
        }

        var sonuc = await _userManager.ChangePasswordAsync(kullanici, model.MevcutSifre, model.YeniSifre);
        if (!sonuc.Succeeded)
        {
            var hataMesaji = string.Join(" ", sonuc.Errors.Select(HataTurkcelestir));
            return Sonuc<bool>.Basarisiz(hataMesaji);
        }

        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AdminUyeSatirViewModel>> AdminUyeListeleAsync(
        string? arama = null,
        CancellationToken cancellationToken = default)
    {
        var uyeRolu = await _db.Roles
            .AsNoTracking()
            .Where(r => r.Name == Roller.Uye)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(uyeRolu))
        {
            return [];
        }

        var uyeIdleri = await _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.RoleId == uyeRolu)
            .Select(ur => ur.UserId)
            .ToListAsync(cancellationToken);

        var simdiUtc = DateTimeOffset.UtcNow;

        var liste = await _db.Users
            .AsNoTracking()
            .Where(u => uyeIdleri.Contains(u.Id))
            .OrderBy(u => u.AdSoyad)
            .ThenBy(u => u.Email)
            .Select(u => new AdminUyeSatirViewModel
            {
                Id = u.Id,
                AdSoyad = string.IsNullOrWhiteSpace(u.AdSoyad) ? (u.Email ?? "Üye") : u.AdSoyad,
                Eposta = u.Email ?? u.UserName ?? string.Empty,
                Telefon = u.Telefon ?? u.PhoneNumber,
                HayvanSayisi = u.EvcilHayvanlar.Count,
                RandevuSayisi = u.EvcilHayvanlar.SelectMany(h => h.Randevular).Count(),
                KilitliMi = u.LockoutEnd.HasValue && u.LockoutEnd.Value > simdiUtc
            })
            .ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(arama))
        {
            var aranan = arama.Trim();
            liste = liste
                .Where(u => TrKultur.CompareInfo.IndexOf(u.AdSoyad, aranan, CompareOptions.IgnoreCase) >= 0
                            || TrKultur.CompareInfo.IndexOf(u.Eposta, aranan, CompareOptions.IgnoreCase) >= 0)
                .ToList();
        }

        return liste;
    }

    private static string HataTurkcelestir(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.DuplicateEmail) => "Bu e-posta adresi zaten kullanılıyor.",
        nameof(IdentityErrorDescriber.DuplicateUserName) => "Bu e-posta adresi zaten kullanılıyor.",
        nameof(IdentityErrorDescriber.PasswordTooShort) => "Şifre en az 3 karakter olmalıdır.",
        nameof(IdentityErrorDescriber.PasswordMismatch) => "Mevcut şifreniz hatalı.",
        nameof(IdentityErrorDescriber.InvalidEmail) => "Geçerli bir e-posta adresi giriniz.",
        _ => error.Description
    };
}
