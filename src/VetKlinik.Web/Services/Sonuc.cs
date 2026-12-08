namespace VetKlinik.Web.Services;

/// <summary>
/// Servis katmanının hata durumlarını istisna fırlatmadan döndürmek için kullandığı ortak sonuç tipi.
/// </summary>
public sealed class Sonuc<T>
{
    public bool Basarili { get; }
    public T? Veri { get; }
    public string? Hata { get; }

    private Sonuc(bool basarili, T? veri, string? hata)
    {
        Basarili = basarili;
        Veri = veri;
        Hata = hata;
    }

    /// <summary>
    /// Başarılı işlem sonucu oluşturur.
    /// </summary>
    public static Sonuc<T> Basari(T veri) => new(true, veri, null);

    /// <summary>
    /// İş kuralı veya doğrulama hatasıyla başarısız sonuç oluşturur.
    /// </summary>
    public static Sonuc<T> Basarisiz(string hata) => new(false, default, hata);
}
