using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.ViewModels.Admin;

/// <summary>
/// Admin veteriner listesi satır modeli.
/// </summary>
public class VeterinerListeSatiriViewModel
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Unvan { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string? HesapEposta { get; set; }
    public bool Aktif { get; set; }
    public List<string> Uzmanliklar { get; set; } = new();
    public List<string> Hizmetler { get; set; } = new();
    public int MusaitlikSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}

/// <summary>
/// Onay kutusu (checkbox) seçimi için sade yardımcı model.
/// </summary>
public class SecimKutusuItem
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Veteriner oluşturma ve düzenleme formu modeli.
/// </summary>
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Ad soyad 3 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Unvan alanı zorunludur.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Unvan 2 ile 100 karakter arasında olmalıdır.")]
    [Display(Name = "Unvan")]
    public string Unvan { get; set; } = "Veteriner Hekim";

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25, ErrorMessage = "Telefon numarası en fazla 25 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;

    public List<int> SeciliHizmetIdleri { get; set; } = new();

    public List<int> SeciliUzmanlikIdleri { get; set; } = new();

    // Oluştururken isteğe bağlı kullanıcı hesabı alanları
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Hesap E-postası (İsteğe bağlı)")]
    public string? HesapEposta { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Geçici şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Geçici Şifre (İsteğe bağlı)")]
    public string? GeciciSifre { get; set; }

    // Formda checkbox listelerini göstermek için
    public List<SecimKutusuItem> TumHizmetler { get; set; } = new();
    public List<SecimKutusuItem> TumUzmanliklar { get; set; } = new();
    public string? MevcutHesapEposta { get; set; }
}

/// <summary>
/// Tek bir müsaitlik aralığı satırı.
/// </summary>
public class MusaitlikSatirViewModel
{
    public int Id { get; set; }
    public DayOfWeek Gun { get; set; }
    public string GunAdi { get; set; } = string.Empty;
    public TimeOnly Baslangic { get; set; }
    public TimeOnly Bitis { get; set; }
}

/// <summary>
/// Hekim detay sayfasında yeni müsaitlik aralığı ekleme formu.
/// </summary>
public class MusaitlikEkleFormViewModel
{
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; } = new(9, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; } = new(17, 0);
}

/// <summary>
/// Hekim detay ve müsaitlik yönetimi sayfası modeli.
/// </summary>
public class VeterinerDetayViewModel
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Unvan { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string? HesapEposta { get; set; }
    public bool Aktif { get; set; }
    public List<string> Uzmanliklar { get; set; } = new();
    public List<string> Hizmetler { get; set; } = new();
    public List<MusaitlikSatirViewModel> Musaitlikler { get; set; } = new();
    public List<CalismaSaatiSatirViewModel> KlinikSaatleri { get; set; } = new();
    public MusaitlikEkleFormViewModel YeniMusaitlik { get; set; } = new();
}
