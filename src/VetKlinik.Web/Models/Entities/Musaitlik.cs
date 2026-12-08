namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Veteriner hekimin belirli bir günde randevu kabul ettiği saat aralığı.
/// </summary>
public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }

    public Veteriner Veteriner { get; set; } = null!;

    public DayOfWeek Gun { get; set; }

    public TimeOnly Baslangic { get; set; }

    public TimeOnly Bitis { get; set; }
}
