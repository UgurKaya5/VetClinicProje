using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels.Account;

/// <summary>
/// Kullanıcı giriş formu modeli.
/// </summary>
public class GirisViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre alanı zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }

    public string? ReturnUrl { get; set; }
}
