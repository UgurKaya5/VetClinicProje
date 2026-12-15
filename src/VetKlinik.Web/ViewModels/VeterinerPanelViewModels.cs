using System.ComponentModel.DataAnnotations;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Veteriner hekimin kendi randevularını Bugün / Yaklaşan / Onay Bekleyen / Geçmiş sekmelerinde gördüğü panel modeli.
/// </summary>
public class VeterinerPanelViewModel
{
    public bool ProfilBagliMi { get; set; } = true;

    public string AktifSekme { get; set; } = "bugun";

    public IReadOnlyList<RandevuDto> Bugun { get; set; } = [];

    public IReadOnlyList<RandevuDto> Yaklasan { get; set; } = [];

    public IReadOnlyList<RandevuDto> Bekleyenler { get; set; } = [];

    public IReadOnlyList<RandevuDto> Gecmis { get; set; } = [];
}

/// <summary>
/// Onaylı ve başlangıç saati gelmiş bir randevuyu muayene notuyla tamamlama form modeli.
/// </summary>
public class MuayeneNotuFormViewModel
{
    public int RandevuId { get; set; }

    [Display(Name = "Tanı")]
    [Required(ErrorMessage = "Tanı alanı zorunludur.")]
    [StringLength(400, ErrorMessage = "Tanı en fazla 400 karakter olabilir.")]
    public string Tani { get; set; } = string.Empty;

    [Display(Name = "Uygulanan Tedavi")]
    [Required(ErrorMessage = "Tedavi alanı zorunludur.")]
    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    public string Tedavi { get; set; } = string.Empty;

    [Display(Name = "Ek Klinik Notları (İsteğe bağlı)")]
    [StringLength(1000, ErrorMessage = "Notlar en fazla 1000 karakter olabilir.")]
    public string? Notlar { get; set; }

    public RandevuDto? RandevuBilgisi { get; set; }
}
