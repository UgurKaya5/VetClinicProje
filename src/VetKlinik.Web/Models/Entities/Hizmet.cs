using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Klinikte sunulan veteriner hizmeti (süre ve ücret bilgisiyle).
/// </summary>
public class Hizmet
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Ad { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Aciklama { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public bool Aktif { get; set; } = true;

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
