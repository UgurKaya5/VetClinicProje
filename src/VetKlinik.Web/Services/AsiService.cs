using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Services;

/// <summary>
/// Aşı kayıtları CRUD ve geçmiş/yaklaşan aşı takvimi kurallarını yürüten servis.
/// </summary>
public class AsiService : IAsiService
{
    private const int YaklasanGunEsigi = 30;
    private readonly AppDbContext _db;

    public AsiService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Sonuc<AsiTakvimiDto>> TakvimGetirAsync(
        int hayvanId,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        DateOnly? bugun = null,
        CancellationToken cancellationToken = default)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Select(h => new { h.Id, h.Ad, h.SahipId })
            .FirstOrDefaultAsync(h => h.Id == hayvanId, cancellationToken);

        if (hayvan is null)
        {
            return Sonuc<AsiTakvimiDto>.Basarisiz("Evcil hayvan bulunamadı.");
        }

        var okuyabilir = await OkumaYetkisiVarMiAsync(hayvan.Id, hayvan.SahipId, kullaniciId, adminMi, veterinerId, cancellationToken);
        if (!okuyabilir)
        {
            return Sonuc<AsiTakvimiDto>.Basarisiz("Evcil hayvan bulunamadı.");
        }

        var referansBugun = bugun ?? DateOnly.FromDateTime(DateTime.Today);
        var yaklasanSinir = referansBugun.AddDays(YaklasanGunEsigi);

        var kayitlar = await _db.AsiKayitlari
            .AsNoTracking()
            .Where(a => a.EvcilHayvanId == hayvanId)
            .ToListAsync(cancellationToken);

        AsiKaydiDto DtoyaCevir(AsiKaydi a)
        {
            var suresiGecti = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value < referansBugun;
            var yaklasiyor = a.SonrakiDozTarihi.HasValue
                             && a.SonrakiDozTarihi.Value >= referansBugun
                             && a.SonrakiDozTarihi.Value <= yaklasanSinir;

            return new AsiKaydiDto(
                a.Id,
                a.EvcilHayvanId,
                a.AsiAdi,
                a.YapildigiTarih,
                a.SonrakiDozTarihi,
                a.Not,
                suresiGecti,
                yaklasiyor);
        }

        var gecmis = kayitlar
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenByDescending(a => a.Id)
            .Select(DtoyaCevir)
            .ToList();

        var yaklasan = kayitlar
            .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= referansBugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(DtoyaCevir)
            .ToList();

        return Sonuc<AsiTakvimiDto>.Basari(new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan));
    }

    /// <inheritdoc />
    public async Task<AsiFormViewModel?> GetirAsync(
        int asiId,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var kayit = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == asiId, cancellationToken);

        if (kayit is null)
        {
            return null;
        }

        if (!await YazmaYetkisiVarMiAsync(kayit.EvcilHayvanId, adminMi, veterinerId, cancellationToken))
        {
            return null;
        }

        return new AsiFormViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            HayvanAdi = kayit.EvcilHayvan.Ad,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Not = kayit.Not
        };
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> EkleAsync(
        AsiFormViewModel model,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        DateOnly? bugun = null,
        CancellationToken cancellationToken = default)
    {
        var hayvanVar = await _db.EvcilHayvanlar
            .AsNoTracking()
            .AnyAsync(h => h.Id == model.EvcilHayvanId, cancellationToken);

        if (!hayvanVar)
        {
            return Sonuc<int>.Basarisiz("Evcil hayvan bulunamadı.");
        }

        if (!await YazmaYetkisiVarMiAsync(model.EvcilHayvanId, adminMi, veterinerId, cancellationToken))
        {
            return Sonuc<int>.Basarisiz("Bu evcil hayvan için aşı kaydı ekleme yetkiniz yok.");
        }

        var hata = AsiKurallariniDogrula(model, bugun ?? DateOnly.FromDateTime(DateTime.Today));
        if (hata is not null)
        {
            return Sonuc<int>.Basarisiz(hata);
        }

        var yeni = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih,
            SonrakiDozTarihi = model.SonrakiDozTarihi,
            Not = string.IsNullOrWhiteSpace(model.Not) ? null : model.Not.Trim()
        };

        _db.AsiKayitlari.Add(yeni);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(yeni.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> GuncelleAsync(
        AsiFormViewModel model,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        DateOnly? bugun = null,
        CancellationToken cancellationToken = default)
    {
        var kayit = await _db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == model.Id, cancellationToken);
        if (kayit is null)
        {
            return Sonuc<bool>.Basarisiz("Aşı kaydı bulunamadı.");
        }

        if (!await YazmaYetkisiVarMiAsync(kayit.EvcilHayvanId, adminMi, veterinerId, cancellationToken))
        {
            return Sonuc<bool>.Basarisiz("Bu aşı kaydını güncelleme yetkiniz yok.");
        }

        var hata = AsiKurallariniDogrula(model, bugun ?? DateOnly.FromDateTime(DateTime.Today));
        if (hata is not null)
        {
            return Sonuc<bool>.Basarisiz(hata);
        }

        kayit.AsiAdi = model.AsiAdi.Trim();
        kayit.YapildigiTarih = model.YapildigiTarih;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        kayit.Not = string.IsNullOrWhiteSpace(model.Not) ? null : model.Not.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> SilAsync(
        int asiId,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var kayit = await _db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == asiId, cancellationToken);
        if (kayit is null)
        {
            return Sonuc<bool>.Basarisiz("Aşı kaydı bulunamadı.");
        }

        if (!await YazmaYetkisiVarMiAsync(kayit.EvcilHayvanId, adminMi, veterinerId, cancellationToken))
        {
            return Sonuc<bool>.Basarisiz("Bu aşı kaydını silme yetkiniz yok.");
        }

        _db.AsiKayitlari.Remove(kayit);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    private async Task<bool> OkumaYetkisiVarMiAsync(
        int hayvanId,
        string sahipId,
        string kullaniciId,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken)
    {
        if (adminMi)
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(kullaniciId) && sahipId == kullaniciId)
        {
            return true;
        }

        if (veterinerId.HasValue)
        {
            return await _db.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == hayvanId
                               && r.VeterinerId == veterinerId.Value
                               && (r.Durum == RandevuDurumu.Bekliyor
                                   || r.Durum == RandevuDurumu.Onaylandi
                                   || r.Durum == RandevuDurumu.Tamamlandi), cancellationToken);
        }

        return false;
    }

    private async Task<bool> YazmaYetkisiVarMiAsync(
        int hayvanId,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken)
    {
        if (adminMi)
        {
            return true;
        }

        if (veterinerId.HasValue)
        {
            return await _db.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == hayvanId
                               && r.VeterinerId == veterinerId.Value
                               && (r.Durum == RandevuDurumu.Bekliyor
                                   || r.Durum == RandevuDurumu.Onaylandi
                                   || r.Durum == RandevuDurumu.Tamamlandi), cancellationToken);
        }

        return false;
    }

    private static string? AsiKurallariniDogrula(AsiFormViewModel model, DateOnly bugun)
    {
        if (string.IsNullOrWhiteSpace(model.AsiAdi) || model.AsiAdi.Trim().Length < 2)
        {
            return "Aşı adı en az 2 karakter olmalıdır.";
        }

        if (model.YapildigiTarih > bugun)
        {
            return "Aşının yapıldığı tarih gelecekte olamaz.";
        }

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value <= model.YapildigiTarih)
        {
            return "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.";
        }

        return null;
    }
}
