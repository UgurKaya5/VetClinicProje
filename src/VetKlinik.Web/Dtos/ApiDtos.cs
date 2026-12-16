namespace VetKlinik.Web.Dtos;

/// <summary>
/// Bir veteriner hekimin sunduğu aktif hizmetin API özet DTO karşılığı.
/// </summary>
public sealed record VeterinerHizmetOzetDto(
    int Id,
    string Ad,
    int SureDakika,
    decimal Ucret);

/// <summary>
/// Bir veteriner hekimin haftalık müsaitlik aralığının API DTO karşılığı.
/// </summary>
public sealed record VeterinerMusaitlikOzetDto(
    DayOfWeek Gun,
    string GunAdi,
    string Baslangic,
    string Bitis);

/// <summary>
/// GET /api/veterinerler ve GET /api/veterinerler/{id} uçlarının döndüğü veteriner DTO karşılığı.
/// </summary>
public sealed record VeterinerApiDto(
    int Id,
    string AdSoyad,
    string Unvan,
    IReadOnlyList<string> Uzmanliklar,
    IReadOnlyList<VeterinerHizmetOzetDto> Hizmetler,
    IReadOnlyList<VeterinerMusaitlikOzetDto> Musaitlikler);

/// <summary>
/// Hizmet bazlı randevu sayısı ve ciro raporunun tek satırı.
/// </summary>
public sealed record HizmetRaporSatiriDto(
    int HizmetId,
    string HizmetAd,
    int RandevuSayisi,
    decimal ToplamCiro);

/// <summary>
/// GET /api/raporlar/hizmetler ucunun döndüğü toplu hizmet ve ciro raporu DTO karşılığı.
/// </summary>
public sealed record HizmetRaporuDto(
    DateOnly? Baslangic,
    DateOnly? Bitis,
    int ToplamRandevuSayisi,
    decimal GenelToplamCiro,
    IReadOnlyList<HizmetRaporSatiriDto> Hizmetler);
