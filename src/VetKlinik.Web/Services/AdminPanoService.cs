using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Admin panosu istatistiklerini ve bugünün randevularını hesaplayan servis.
/// </summary>
public class AdminPanoService : IAdminPanoService
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public AdminPanoService(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    /// <inheritdoc />
    public async Task<AdminPanoViewModel> PanoGetirAsync(DateOnly? bugun = null, CancellationToken cancellationToken = default)
    {
        var tarih = bugun ?? DateOnly.FromDateTime(DateTime.Today);
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var hekimSayisi = await _db.Veterinerler.AsNoTracking().CountAsync(cancellationToken);
        var uyeler = await _userManager.GetUsersInRoleAsync(Roller.Uye);
        var hayvanSayisi = await _db.EvcilHayvanlar.AsNoTracking().CountAsync(cancellationToken);
        var bekleyenSayisi = await _db.Randevular.AsNoTracking()
            .CountAsync(r => r.Durum == RandevuDurumu.Bekliyor, cancellationToken);
        var aktifHizmetSayisi = await _db.Hizmetler.AsNoTracking()
            .CountAsync(h => h.Aktif, cancellationToken);

        var bugununRandevulari = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.Baslangic >= gunBaslangic && r.Baslangic < gunBitis)
            .OrderBy(r => r.Baslangic)
            .Select(r => new BugunRandevuSatiri
            {
                Id = r.Id,
                Baslangic = r.Baslangic,
                Bitis = r.Bitis,
                HayvanAdi = r.EvcilHayvan.Ad,
                SahipAdi = string.IsNullOrWhiteSpace(r.EvcilHayvan.Sahip.AdSoyad)
                    ? (r.EvcilHayvan.Sahip.Email ?? "Üye")
                    : r.EvcilHayvan.Sahip.AdSoyad,
                VeterinerAdi = r.Veteriner.AdSoyad,
                HizmetAdi = r.Hizmet.Ad,
                Durum = r.Durum
            })
            .ToListAsync(cancellationToken);

        return new AdminPanoViewModel
        {
            HekimSayisi = hekimSayisi,
            UyeSayisi = uyeler.Count,
            EvcilHayvanSayisi = hayvanSayisi,
            BekleyenRandevuSayisi = bekleyenSayisi,
            AktifHizmetSayisi = aktifHizmetSayisi,
            BugununRandevulari = bugununRandevulari
        };
    }
}
