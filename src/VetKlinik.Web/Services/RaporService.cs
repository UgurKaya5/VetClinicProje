using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>
/// Onaylı ve tamamlanmış randevular üzerinden hizmet bazlı adet ve ciro raporlarını hesaplayan servis.
/// </summary>
public class RaporService : IRaporService
{
    private readonly AppDbContext _db;

    public RaporService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Sonuc<HizmetRaporuDto>> HizmetRaporuGetirAsync(
        DateOnly? baslangic = null,
        DateOnly? bitis = null,
        CancellationToken cancellationToken = default)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis.Value < baslangic.Value)
        {
            return Sonuc<HizmetRaporuDto>.Basarisiz("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        var sorgu = _db.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic.HasValue)
        {
            var basDt = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= basDt);
        }

        if (bitis.HasValue)
        {
            var bitDt = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < bitDt);
        }

        // SQLite decimal Sum desteklemediği için yalın projeksiyonu çekip LINQ GroupBy ile topluyoruz.
        var kayitlar = await sorgu
            .Select(r => new
            {
                r.HizmetId,
                HizmetAd = r.Hizmet.Ad,
                r.Ucret
            })
            .ToListAsync(cancellationToken);

        var satirlar = kayitlar
            .GroupBy(x => new { x.HizmetId, x.HizmetAd })
            .Select(g => new HizmetRaporSatiriDto(
                g.Key.HizmetId,
                g.Key.HizmetAd,
                g.Count(),
                g.Sum(x => x.Ucret)))
            .OrderByDescending(s => s.ToplamCiro)
            .ThenBy(s => s.HizmetAd)
            .ToList();

        var toplamAdet = satirlar.Sum(s => s.RandevuSayisi);
        var genelCiro = satirlar.Sum(s => s.ToplamCiro);

        return Sonuc<HizmetRaporuDto>.Basari(new HizmetRaporuDto(
            baslangic,
            bitis,
            toplamAdet,
            genelCiro,
            satirlar));
    }
}
