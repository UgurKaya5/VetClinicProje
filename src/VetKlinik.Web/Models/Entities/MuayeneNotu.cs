using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Tamamlanan bir randevuya hekimin girdiği tanı, tedavi ve klinik notu (1-1 ilişki).
/// </summary>
public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }

    public Randevu Randevu { get; set; } = null!;

    [MaxLength(400)]
    public string Tani { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Tedavi { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Notlar { get; set; }

    public DateTime Tarih { get; set; }
}
