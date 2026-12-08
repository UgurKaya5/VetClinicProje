using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Bir evcil hayvana uygulanan aşı ve varsa bir sonraki doz tarihi.
/// </summary>
public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    [MaxLength(120)]
    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly YapildigiTarih { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }

    [MaxLength(500)]
    public string? Not { get; set; }
}
