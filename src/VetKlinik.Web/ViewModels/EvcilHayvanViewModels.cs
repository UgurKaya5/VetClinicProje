using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Evcil hayvan türleri için izinli sabit liste.
/// </summary>
public static class HayvanTurleri
{
    public static readonly string[] Liste =
    [
        "Kedi",
        "Köpek",
        "Kuş",
        "Tavşan",
        "Hamster",
        "Diğer"
    ];
}

/// <summary>
/// Evcil hayvan oluşturma ve düzenleme formu modeli.
/// SahipId güvenlik gereği formda yer almaz; ICurrentUserService üzerinden atanır.
/// </summary>
public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Ad 2 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür seçimi zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Irk 2 ile 80 karakter arasında olmalıdır.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

    [Required(ErrorMessage = "Kilo alanı zorunludur.")]
    [Range(0.1, 200.0, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; } = 4.0m;

    [Display(Name = "Fotoğraf (İsteğe bağlı — jpg, png, webp, en fazla 2 MB)")]
    public IFormFile? Fotograf { get; set; }

    public string? MevcutFotografYolu { get; set; }

    public string? SahipBilgisi { get; set; }
}

/// <summary>
/// Üye ve Admin evcil hayvan listesi satır/kart modeli.
/// </summary>
public class EvcilHayvanListeItemViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotografYolu { get; set; }
    public string SahipAdi { get; set; } = string.Empty;
    public string? SahipEposta { get; set; }
    public int AsiSayisi { get; set; }
    public int RandevuSayisi { get; set; }
}

/// <summary>
/// Hayvan detay sayfasındaki randevu sekmesi satırı (Faz 9–10'da muayene notlarıyla genişler).
/// </summary>
public class HayvanRandevuOzetViewModel
{
    public int Id { get; set; }
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public string VeterinerAdi { get; set; } = string.Empty;
    public RandevuDurumu Durum { get; set; }
    public string? Tani { get; set; }
    public string? Tedavi { get; set; }
    public string? MuayeneNotlari { get; set; }
}

/// <summary>
/// Evcil hayvan detay sayfası modeli (Bilgiler + Aşılar + Randevular sekmeleri).
/// </summary>
public class EvcilHayvanDetayViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public DateOnly DogumTarihi { get; set; }
    public decimal Kilo { get; set; }
    public string? FotografYolu { get; set; }
    public string SahipAdi { get; set; } = string.Empty;
    public string? SahipEposta { get; set; }
    public bool AsiDuzenleyebilirMi { get; set; }
    public AsiTakvimiDto AsiTakvimi { get; set; } = null!;
    public List<HayvanRandevuOzetViewModel> Randevular { get; set; } = new();
}

/// <summary>
/// Aşı kaydı oluşturma ve düzenleme formu modeli.
/// </summary>
public class AsiFormViewModel
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Aşı adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly YapildigiTarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi (İsteğe bağlı)")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Not { get; set; }

    public string? ReturnUrl { get; set; }
}
