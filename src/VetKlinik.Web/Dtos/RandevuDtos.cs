using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Dtos;

/// <summary>
/// Tek bir veteriner hekimin belirli bir gün için randevu alabileceği uygun başlangıç saatleri.
/// </summary>
public sealed record HekimUygunSaatleriDto(
    int VeterinerId,
    string VeterinerAdSoyad,
    string VeterinerUnvan,
    IReadOnlyList<string> Saatler);

/// <summary>
/// Belirli bir hizmet ve tarih için klinik ve hekim bazlı uygun saat sonuçları.
/// </summary>
public sealed record GunlukMusaitlikDto(
    int HizmetId,
    string HizmetAd,
    int SureDakika,
    decimal Ucret,
    DateOnly Tarih,
    bool KlinikKapaliMi,
    IReadOnlyList<HekimUygunSaatleriDto> Hekimler);

/// <summary>
/// Tamamlanan bir randevuya ait muayene notu DTO karşılığı.
/// </summary>
public sealed record MuayeneNotuDto(
    int Id,
    string Tani,
    string Tedavi,
    string? Notlar,
    DateTime Tarih);

/// <summary>
/// MVC, REST API ve MCP katmanlarının ortak kullandığı randevu DTO karşılığı.
/// </summary>
public sealed record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string HayvanAdi,
    string HayvanTuru,
    string SahipId,
    string SahipAdSoyad,
    int VeterinerId,
    string VeterinerAdSoyad,
    string VeterinerUnvan,
    int HizmetId,
    string HizmetAd,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    RandevuDurumu Durum,
    string DurumMetni,
    string? RedNedeni,
    string? SahipNotu,
    DateTime OlusturmaTarihi,
    MuayeneNotuDto? MuayeneNotu);

/// <summary>
/// Yeni randevu oluşturma isteği. Sahip kimliği buradan alınmaz; oturumdan gelir.
/// </summary>
public sealed record RandevuOlusturIstegi(
    int EvcilHayvanId,
    int HizmetId,
    int VeterinerId,
    DateTime Baslangic,
    string? SahipNotu = null);

/// <summary>
/// Yönetici tarafından mevcut bir randevunun tarih, hekim veya hizmet bilgisini güncelleme isteği.
/// </summary>
public sealed record RandevuGuncelleIstegi(
    int Id,
    int HizmetId,
    int VeterinerId,
    DateTime Baslangic,
    string? SahipNotu = null);

/// <summary>
/// Onaylı bir randevuyu tamamlarken hekimin girdiği muayene notu isteği.
/// </summary>
public sealed record MuayeneNotuIstegi(
    string Tani,
    string Tedavi,
    string? Notlar = null);

/// <summary>
/// Yönetici randevu listesi için isteğe bağlı süzme ölçütleri.
/// </summary>
public sealed record RandevuFiltreIstegi(
    RandevuDurumu? Durum = null,
    DateOnly? BaslangicTarihi = null,
    DateOnly? BitisTarihi = null,
    int? VeterinerId = null);
