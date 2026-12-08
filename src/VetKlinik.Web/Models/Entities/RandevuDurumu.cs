namespace VetKlinik.Web.Models.Entities;

/// <summary>
/// Randevunun yaşam döngüsü durumları. Çakışma hesabına yalnızca Bekliyor ve Onaylandi girer.
/// </summary>
public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}
