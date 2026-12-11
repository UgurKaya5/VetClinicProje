using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.ViewModels;

/// <summary>
/// Herkese açık ana sayfa görünüm modeli (veritabanındaki gerçek verilerle beslenir).
/// </summary>
public class AnaSayfaViewModel
{
    public List<CalismaSaatiSatirViewModel> KlinikSaatleri { get; set; } = new();
    public List<AnaSayfaHizmetItem> Hizmetler { get; set; } = new();
    public List<HekimKartViewModel> Hekimler { get; set; } = new();
}

/// <summary>
/// Ana sayfadaki hizmet kartı modeli.
/// </summary>
public class AnaSayfaHizmetItem
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
}

/// <summary>
/// Ana sayfa ve herkese açık Hekimlerimiz sayfasındaki hekim kartı modeli.
/// </summary>
public class HekimKartViewModel
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string Unvan { get; set; } = string.Empty;
    public string BasHarfler { get; set; } = string.Empty;
    public List<string> Uzmanliklar { get; set; } = new();
    public List<string> Hizmetler { get; set; } = new();
    public List<string> CalismaGunleri { get; set; } = new();
}
