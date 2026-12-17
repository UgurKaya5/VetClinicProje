namespace VetKlinik.Web.ViewModels.Admin;

/// <summary>
/// Admin panelindeki kayıtlı üye listesi satırı.
/// </summary>
public class AdminUyeSatirViewModel
{
    public string Id { get; set; } = string.Empty;

    public string AdSoyad { get; set; } = string.Empty;

    public string Eposta { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    public int HayvanSayisi { get; set; }

    public int RandevuSayisi { get; set; }

    public bool KilitliMi { get; set; }
}

/// <summary>
/// Admin panelindeki kayıtlı üyeler sayfası görünüm modeli.
/// </summary>
public class AdminUyeListeViewModel
{
    public string? Arama { get; set; }

    public IReadOnlyList<AdminUyeSatirViewModel> Uyeler { get; set; } = [];
}
