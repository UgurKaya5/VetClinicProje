using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>
/// MCP erişim anahtarı yaşam döngüsünü ve SHA-256 tabanlı Bearer token doğrulamasını yürüten servis.
/// </summary>
public class McpTokenService : IMcpTokenService
{
    private const string AnahtarOneki = "ptc_";
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public McpTokenService(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    /// <summary>
    /// Düz anahtardan küçük harfli 64 karakterlik SHA-256 hex özeti üretir.
    /// </summary>
    public static string HashHesapla(string duzAnahtar)
    {
        var baytlar = Encoding.UTF8.GetBytes(duzAnahtar.Trim());
        var ozet = SHA256.HashData(baytlar);
        return Convert.ToHexString(ozet).ToLowerInvariant();
    }

    /// <inheritdoc />
    public async Task<Sonuc<McpAnahtarOlusturulduDto>> OlusturAsync(
        string kullaniciId,
        string ad,
        int? gecerlilikGun = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Sonuc<McpAnahtarOlusturulduDto>.Basarisiz("Geçersiz kullanıcı bilgisi.");
        }

        var temizAd = ad?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(temizAd))
        {
            return Sonuc<McpAnahtarOlusturulduDto>.Basarisiz("Anahtar adı zorunludur.");
        }

        if (temizAd.Length > 100)
        {
            return Sonuc<McpAnahtarOlusturulduDto>.Basarisiz("Anahtar adı en fazla 100 karakter olabilir.");
        }

        if (gecerlilikGun.HasValue && (gecerlilikGun.Value < 1 || gecerlilikGun.Value > 365))
        {
            return Sonuc<McpAnahtarOlusturulduDto>.Basarisiz("Geçerlilik süresi 1 ile 365 gün arasında olmalıdır.");
        }

        var rastgeleBayt = RandomNumberGenerator.GetBytes(32);
        var urlGuvenli = Convert.ToBase64String(rastgeleBayt)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        var duzAnahtar = $"{AnahtarOneki}{urlGuvenli}";
        var hash = HashHesapla(duzAnahtar);
        var simdiUtc = DateTime.UtcNow;
        DateTime? sonKullanma = gecerlilikGun.HasValue ? simdiUtc.AddDays(gecerlilikGun.Value) : null;

        var kayit = new McpErisimAnahtari
        {
            KullaniciId = kullaniciId,
            Ad = temizAd,
            TokenHash = hash,
            OlusturmaTarihi = simdiUtc,
            SonKullanma = sonKullanma,
            IptalEdildi = false
        };

        _db.McpErisimAnahtarlari.Add(kayit);
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<McpAnahtarOlusturulduDto>.Basari(new McpAnahtarOlusturulduDto(
            kayit.Id,
            kayit.Ad,
            duzAnahtar,
            kayit.OlusturmaTarihi,
            kayit.SonKullanma));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<McpAnahtarOzetDto>> ListeleAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        var simdiUtc = DateTime.UtcNow;
        var kayitlar = await _db.McpErisimAnahtarlari
            .AsNoTracking()
            .Where(m => m.KullaniciId == kullaniciId)
            .OrderByDescending(m => m.OlusturmaTarihi)
            .Select(m => new
            {
                m.Id,
                m.Ad,
                m.OlusturmaTarihi,
                m.SonKullanma,
                m.IptalEdildi
            })
            .ToListAsync(cancellationToken);

        return kayitlar
            .Select(m => new McpAnahtarOzetDto(
                m.Id,
                m.Ad,
                m.OlusturmaTarihi,
                m.SonKullanma,
                m.IptalEdildi,
                m.SonKullanma.HasValue && m.SonKullanma.Value <= simdiUtc))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> IptalEtAsync(
        int anahtarId,
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        var kayit = await _db.McpErisimAnahtarlari
            .FirstOrDefaultAsync(m => m.Id == anahtarId && m.KullaniciId == kullaniciId, cancellationToken);

        if (kayit is null)
        {
            return Sonuc<bool>.Basarisiz("Erişim anahtarı bulunamadı.");
        }

        if (kayit.IptalEdildi)
        {
            return Sonuc<bool>.Basari(true);
        }

        kayit.IptalEdildi = true;
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<McpDogrulanmisKullaniciDto?> DogrulaAsync(
        string duzAnahtar,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(duzAnahtar))
        {
            return null;
        }

        var hash = HashHesapla(duzAnahtar);
        var kayit = await _db.McpErisimAnahtarlari
            .AsNoTracking()
            .Include(m => m.Kullanici)
            .FirstOrDefaultAsync(m => m.TokenHash == hash, cancellationToken);

        if (kayit is null || kayit.IptalEdildi)
        {
            return null;
        }

        if (kayit.SonKullanma.HasValue && kayit.SonKullanma.Value <= DateTime.UtcNow)
        {
            return null;
        }

        var roller = await _userManager.GetRolesAsync(kayit.Kullanici);
        var eposta = kayit.Kullanici.Email ?? kayit.Kullanici.UserName ?? kayit.KullaniciId;

        return new McpDogrulanmisKullaniciDto(
            kayit.KullaniciId,
            eposta,
            kayit.Kullanici.AdSoyad,
            roller.ToList());
    }
}
