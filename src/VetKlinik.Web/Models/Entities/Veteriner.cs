using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Klinikte görev yapan veteriner hekim kaydı.
/// </summary>
public class Veteriner
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Unvan { get; set; } = string.Empty;

    [MaxLength(25)]
    public string? Telefon { get; set; }

    public string? KullaniciId { get; set; }

    public AppUser? Kullanici { get; set; }

    public bool Aktif { get; set; } = true;

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<UzmanlikAlani> UzmanlikAlanlari { get; set; } = new List<UzmanlikAlani>();

    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();

    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
