namespace VetKlinik.Web.Dtos;

/// <summary>
/// Kullanıcının MCP erişim anahtarı listesindeki özet satır bilgisi (düz anahtar asla yer almaz).
/// </summary>
public sealed record McpAnahtarOzetDto(
    int Id,
    string Ad,
    DateTime OlusturmaTarihi,
    DateTime? SonKullanma,
    bool IptalEdildi,
    bool SuresiDolduMu);

/// <summary>
/// Yeni oluşturulan MCP anahtarı için yalnızca tek seferliğine döndürülen düz anahtar sonucu.
/// </summary>
public sealed record McpAnahtarOlusturulduDto(
    int Id,
    string Ad,
    string DuzAnahtar,
    DateTime OlusturmaTarihi,
    DateTime? SonKullanma);

/// <summary>
/// Bearer token doğrulaması sonucu kimlik bilgileri çözümlenmiş kullanıcı özeti.
/// </summary>
public sealed record McpDogrulanmisKullaniciDto(
    string KullaniciId,
    string Eposta,
    string? AdSoyad,
    IReadOnlyList<string> Roller);

/// <summary>
/// MCP hayvanlarim aracı çıktısı.
/// </summary>
public sealed record McpHayvanDto(
    int Id,
    string Ad,
    string Tur,
    string? Irk,
    DateOnly? DogumTarihi,
    decimal? Kilo,
    int AsiSayisi,
    int RandevuSayisi);

/// <summary>
/// MCP hizmetler aracı çıktısı.
/// </summary>
public sealed record McpHizmetDto(
    int Id,
    string Ad,
    string? Aciklama,
    int SureDakika,
    decimal Ucret);

/// <summary>
/// MCP uygun_saatler aracı çıktısı.
/// </summary>
public sealed record McpUygunSaatlerYaniti(
    bool Basarili,
    string Mesaj,
    GunlukMusaitlikDto? Musaitlik);

/// <summary>
/// MCP asi_takvimi aracı çıktısı.
/// </summary>
public sealed record McpAsiTakvimiYaniti(
    bool Basarili,
    string Mesaj,
    AsiTakvimiDto? Takvim);

/// <summary>
/// MCP randevu_olustur aracı çıktısı.
/// </summary>
public sealed record McpRandevuOlusturYaniti(
    bool Basarili,
    string Mesaj,
    RandevuDto? Randevu);
