using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.ViewModels.Admin;

/// <summary>
/// Admin randevu yönetimi filtresi ve sonuç listesini taşıyan ViewModel.
/// </summary>
public class AdminRandevuListeViewModel
{
    public RandevuDurumu? Durum { get; set; }

    public DateOnly? BaslangicTarihi { get; set; }

    public DateOnly? BitisTarihi { get; set; }

    public int? VeterinerId { get; set; }

    public IReadOnlyList<RandevuDto> Randevular { get; set; } = [];

    public List<SecimKutusuItem> Veterinerler { get; set; } = [];
}

/// <summary>
/// Yönetici tarafından bekleyen veya onaylı bir randevuyu yeniden planlama / düzenleme form modeli.
/// </summary>
public class AdminRandevuDuzenleViewModel
{
    public int Id { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Display(Name = "Veteriner Hekim")]
    [Required(ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir veteriner hekim seçiniz.")]
    public int VeterinerId { get; set; }

    [Display(Name = "Tarih")]
    [Required(ErrorMessage = "Lütfen bir tarih seçiniz.")]
    public DateOnly Tarih { get; set; }

    [Display(Name = "Başlangıç Saati (15 dk adımı)")]
    [Required(ErrorMessage = "Lütfen bir başlangıç saati seçiniz.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Geçerli bir saat giriniz (SS:DD).")]
    public string Saat { get; set; } = "09:00";

    [Display(Name = "Sahip Notu")]
    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? SahipNotu { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string SahipAdSoyad { get; set; } = string.Empty;

    public string DurumMetni { get; set; } = string.Empty;

    public List<HizmetSecenekItem> Hizmetler { get; set; } = [];

    public List<SecimKutusuItem> Veterinerler { get; set; } = [];
}
