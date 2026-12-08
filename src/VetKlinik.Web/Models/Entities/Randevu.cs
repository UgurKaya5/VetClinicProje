using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Klinik randevu kaydı. Hizmet süresi ve ücreti oluşturulduğu andaki değerle kopyalanır.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }

    public Hizmet Hizmet { get; set; } = null!;

    public DateTime Baslangic { get; set; }

    public DateTime Bitis { get; set; }

    public int SureDakika { get; set; }

    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [MaxLength(400)]
    public string? RedNedeni { get; set; }

    [MaxLength(500)]
    public string? SahipNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; }

    public MuayeneNotu? MuayeneNotu { get; set; }
}
