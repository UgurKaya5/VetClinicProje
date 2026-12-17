using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Oturumdaki kullanıcının ad-soyad ve telefon bilgilerini güncelleme formu.
/// </summary>
public class ProfilBilgiFormViewModel
{
    [Display(Name = "E-posta Adresi")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Ad soyad 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [StringLength(25, ErrorMessage = "Telefon numarası en fazla 25 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }
}

/// <summary>
/// Oturumdaki kullanıcının şifresini değiştirme formu.
/// </summary>
public class SifreDegistirFormViewModel
{
    [Required(ErrorMessage = "Mevcut şifrenizi giriniz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut Şifre")]
    public string MevcutSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Yeni şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni Şifre")]
    public string YeniSifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yeni şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(YeniSifre), ErrorMessage = "Yeni şifreler birbiriyle eşleşmiyor.")]
    [Display(Name = "Yeni Şifre (Tekrar)")]
    public string YeniSifreTekrar { get; set; } = string.Empty;
}

/// <summary>
/// Profilim sayfasının bileşik görünüm modeli.
/// </summary>
public class ProfilSayfaViewModel
{
    public ProfilBilgiFormViewModel BilgiForm { get; set; } = new();

    public SifreDegistirFormViewModel SifreForm { get; set; } = new();

    public string RolEtiketi { get; set; } = "Üye";
}
