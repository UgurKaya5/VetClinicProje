using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Randevu alma formunda kullanıcının evcil hayvan seçimi için hafif liste öğesi.
/// </summary>
public sealed record EvcilHayvanSecenekItem(int Id, string Ad, string Tur, string Irk);

/// <summary>
/// Randevu alma formunda aktif hizmet seçimi için hafif liste öğesi.
/// </summary>
public sealed record HizmetSecenekItem(int Id, string Ad, int SureDakika, decimal Ucret);

/// <summary>
/// Üyenin "Randevu Al" ekranı için iki taraflı doğrulamalı form modeli.
/// Sahip kimliği formda tutulmaz; oturumdaki ICurrentUserService üzerinden alınır.
/// </summary>
public class RandevuAlViewModel
{
    [Display(Name = "Evcil Hayvan")]
    [Required(ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Display(Name = "Tarih")]
    [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
    public DateOnly Tarih { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "Veteriner Hekim")]
    [Required(ErrorMessage = "Lütfen uygun bir hekim ve saat seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen uygun bir hekim ve saat seçiniz.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Saat")]
    [Required(ErrorMessage = "Lütfen uygun bir saat seçiniz.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Geçerli bir randevu saati seçiniz.")]
    public string? Saat { get; set; }

    [Display(Name = "Hekime Not (İsteğe bağlı)")]
    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? SahipNotu { get; set; }

    public List<EvcilHayvanSecenekItem> Hayvanlar { get; set; } = [];

    public List<HizmetSecenekItem> Hizmetler { get; set; } = [];
}

/// <summary>
/// Randevu durumlarının PatiCan temasına uyumlu rozet CSS sınıfları.
/// </summary>
public static class RandevuDurumStilleri
{
    /// <summary>
    /// Randevu durumuna karşılık gelen rozet CSS sınıfını döner.
    /// </summary>
    public static string RozetSinifi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "pc-status-badge pc-status-pending",
        RandevuDurumu.Onaylandi => "pc-status-badge pc-status-approved",
        RandevuDurumu.Tamamlandi => "pc-status-badge pc-status-completed",
        RandevuDurumu.Reddedildi => "pc-status-badge pc-status-rejected",
        RandevuDurumu.IptalEdildi => "pc-status-badge pc-status-cancelled",
        _ => "pc-status-badge pc-status-cancelled"
    };
}
