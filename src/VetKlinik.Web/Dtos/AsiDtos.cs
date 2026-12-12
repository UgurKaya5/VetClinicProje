namespace VetKlinik.Web.Dtos;

/// <summary>
/// Tek bir aşı kaydının API, MCP ve arayüz için ortak DTO karşılığı.
/// </summary>
public sealed record AsiKaydiDto(
    int Id,
    int EvcilHayvanId,
    string AsiAdi,
    DateOnly YapildigiTarih,
    DateOnly? SonrakiDozTarihi,
    string? Not,
    bool SuresiGectiMi,
    bool YaklasiyorMu);

/// <summary>
/// Bir evcil hayvanın geçmiş ve yaklaşan aşı takvimini taşıyan ortak DTO.
/// </summary>
public sealed record AsiTakvimiDto(
    int EvcilHayvanId,
    string HayvanAdi,
    IReadOnlyList<AsiKaydiDto> Gecmis,
    IReadOnlyList<AsiKaydiDto> Yaklasan);
