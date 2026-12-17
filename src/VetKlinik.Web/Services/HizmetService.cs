using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Klinik hizmetlerinin CRUD ve iş kurallarını yöneten servis.
/// </summary>
public class HizmetService : IHizmetService
{
    private readonly AppDbContext _db;

    public HizmetService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<HizmetListeSatiriViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .OrderByDescending(h => h.Aktif)
            .ThenBy(h => h.Ad)
            .Select(h => new HizmetListeSatiriViewModel
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                Aktif = h.Aktif,
                RandevuSayisi = h.Randevular.Count
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<HizmetListeSatiriViewModel?> GetirAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HizmetListeSatiriViewModel
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                Aktif = h.Aktif,
                RandevuSayisi = h.Randevular.Count
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> OlusturAsync(HizmetFormViewModel model, CancellationToken cancellationToken = default)
    {
        var dogrulamaHatasi = HizmetKurallariniDogrula(model);
        if (dogrulamaHatasi is not null)
        {
            return Sonuc<int>.Basarisiz(dogrulamaHatasi);
        }

        var ad = model.Ad.Trim();
        var ayniAdVar = await _db.Hizmetler
            .AsNoTracking()
            .AnyAsync(h => h.Ad.ToLower() == ad.ToLower(), cancellationToken);

        if (ayniAdVar)
        {
            return Sonuc<int>.Basarisiz("Bu isimde bir hizmet zaten kayıtlı.");
        }

        var hizmet = new Hizmet
        {
            Ad = ad,
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            Aktif = model.Aktif
        };

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(hizmet.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> GuncelleAsync(HizmetFormViewModel model, CancellationToken cancellationToken = default)
    {
        var dogrulamaHatasi = HizmetKurallariniDogrula(model);
        if (dogrulamaHatasi is not null)
        {
            return Sonuc<bool>.Basarisiz(dogrulamaHatasi);
        }

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == model.Id, cancellationToken);
        if (hizmet is null)
        {
            return Sonuc<bool>.Basarisiz("Güncellenecek hizmet bulunamadı.");
        }

        var ad = model.Ad.Trim();
        var ayniAdVar = await _db.Hizmetler
            .AsNoTracking()
            .AnyAsync(h => h.Id != model.Id && h.Ad.ToLower() == ad.ToLower(), cancellationToken);

        if (ayniAdVar)
        {
            return Sonuc<bool>.Basarisiz("Bu isimde başka bir hizmet zaten kayıtlı.");
        }

        var pasifeAlindi = hizmet.Aktif && !model.Aktif;
        hizmet.Ad = ad;
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;
        hizmet.Aktif = model.Aktif;

        if (pasifeAlindi)
        {
            await BekleyenGelecekRandevulariReddetAsync(hizmet.Id, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<HizmetSilmeSonucu>> SilVeyaPasifeAlAsync(int id, CancellationToken cancellationToken = default)
    {
        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (hizmet is null)
        {
            return Sonuc<HizmetSilmeSonucu>.Basarisiz("Hizmet bulunamadı.");
        }

        var randevuVarMi = await _db.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.HizmetId == id, cancellationToken);

        if (randevuVarMi)
        {
            hizmet.Aktif = false;
            await BekleyenGelecekRandevulariReddetAsync(hizmet.Id, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return Sonuc<HizmetSilmeSonucu>.Basari(new HizmetSilmeSonucu(
                PasifeAlindi: true,
                Mesaj: $"\"{hizmet.Ad}\" hizmetine bağlı randevu kayıtları bulunduğu için silinmedi; pasife alındı ve ileri tarihli bekleyen randevuları kapatıldı."));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<HizmetSilmeSonucu>.Basari(new HizmetSilmeSonucu(
            PasifeAlindi: false,
            Mesaj: $"\"{hizmet.Ad}\" hizmeti kalıcı olarak silindi."));
    }

    private async Task BekleyenGelecekRandevulariReddetAsync(int hizmetId, CancellationToken cancellationToken)
    {
        var simdi = DateTime.Now;
        var bekleyenler = await _db.Randevular
            .Where(r => r.HizmetId == hizmetId
                        && r.Durum == RandevuDurumu.Bekliyor
                        && r.Baslangic > simdi)
            .ToListAsync(cancellationToken);

        foreach (var randevu in bekleyenler)
        {
            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = "İlgili hizmet pasife alındığı için randevu otomatik reddedildi.";
        }
    }

    private static string? HizmetKurallariniDogrula(HizmetFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad))
        {
            return "Hizmet adı boş bırakılamaz.";
        }

        if (model.SureDakika < 15 || model.SureDakika > 480)
        {
            return "Hizmet süresi 15 ile 480 dakika arasında olmalıdır.";
        }

        if (model.SureDakika % 15 != 0)
        {
            return "Hizmet süresi 15 dakikanın katı olmalıdır (ör. 15, 30, 45, 60).";
        }

        if (model.Ucret <= 0)
        {
            return "Hizmet ücreti 0'dan büyük olmalıdır.";
        }

        return null;
    }
}
