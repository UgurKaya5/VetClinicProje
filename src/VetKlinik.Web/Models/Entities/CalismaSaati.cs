namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Kliniğin haftanın günlerine göre açılış ve kapanış saatlerini tutar.
/// </summary>
public class CalismaSaati
{
    public int Id { get; set; }

    public DayOfWeek Gun { get; set; }

    public TimeOnly Acilis { get; set; }

    public TimeOnly Kapanis { get; set; }

    public bool KapaliMi { get; set; }
}
