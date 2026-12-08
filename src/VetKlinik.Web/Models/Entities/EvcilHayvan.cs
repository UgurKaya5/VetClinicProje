using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Üyeye ait evcil hayvan profili.
/// </summary>
public class EvcilHayvan
{
    public int Id { get; set; }

    public string SahipId { get; set; } = string.Empty;

    public AppUser Sahip { get; set; } = null!;

    [MaxLength(80)]
    public string Ad { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Tur { get; set; } = string.Empty;

    [MaxLength(80)]
    public string Irk { get; set; } = string.Empty;

    public DateOnly DogumTarihi { get; set; }

    public decimal Kilo { get; set; }

    [MaxLength(300)]
    public string? FotografYolu { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
