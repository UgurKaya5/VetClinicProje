using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.ViewModels.Admin;

/// <summary>
/// Admin ana pano özet istatistikleri ve bugünün randevu listesi.
/// </summary>
public class AdminPanoViewModel
{
    public int HekimSayisi { get; set; }
    public int UyeSayisi { get; set; }
    public int EvcilHayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int AktifHizmetSayisi { get; set; }
    public List<BugunRandevuSatiri> BugununRandevulari { get; set; } = new();
}

/// <summary>
/// Admin panosunda bugünün randevularını özetleyen satır modeli.
/// </summary>
public class BugunRandevuSatiri
{
    public int Id { get; set; }
    public DateTime Baslangic { get; set; }
    public DateTime Bitis { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string SahipAdi { get; set; } = string.Empty;
    public string VeterinerAdi { get; set; } = string.Empty;
    public string HizmetAdi { get; set; } = string.Empty;
    public RandevuDurumu Durum { get; set; }
}

/// <summary>
/// Hizmet oluşturma ve düzenleme formu modeli.
/// </summary>
public class HizmetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Hizmet adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "Süre (dakika) alanı zorunludur.")]
    [Range(15, 480, ErrorMessage = "Süre 15 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Required(ErrorMessage = "Ücret alanı zorunludur.")]
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Ücret 0'dan büyük olmalıdır.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    [Display(Name = "Aktif")]
    public bool Aktif { get; set; } = true;
}

/// <summary>
/// Hizmet liste ve silme onay ekranı için özet model.
/// </summary>
public class HizmetListeSatiriViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool Aktif { get; set; }
    public int RandevuSayisi { get; set; }
}

/// <summary>
/// Uzmanlık alanı oluşturma ve düzenleme formu modeli.
/// </summary>
public class UzmanlikAlaniFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık alanı adı zorunludur.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Uzmanlık adı 2 ile 120 karakter arasında olmalıdır.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;
}

/// <summary>
/// Uzmanlık alanı liste ve silme onay ekranı modeli.
/// </summary>
public class UzmanlikAlaniListeViewModel
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public int VeterinerSayisi { get; set; }
}

/// <summary>
/// Klinik haftalık çalışma saatleri (7 gün tek form).
/// </summary>
public class CalismaSaatleriFormViewModel
{
    public List<CalismaSaatiSatirViewModel> Gunler { get; set; } = new();
}

/// <summary>
/// Tek bir günün çalışma saati form satırı.
/// </summary>
public class CalismaSaatiSatirViewModel
{
    public int Id { get; set; }
    public DayOfWeek Gun { get; set; }
    public string GunAdi { get; set; } = string.Empty;

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    [Display(Name = "Kapalı")]
    public bool KapaliMi { get; set; }
}
