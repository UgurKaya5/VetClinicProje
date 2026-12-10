using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Uzmanlık alanı CRUD ve iş kurallarını yöneten servis.
/// </summary>
public class UzmanlikAlaniService : IUzmanlikAlaniService
{
    private readonly AppDbContext _db;

    public UzmanlikAlaniService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<List<UzmanlikAlaniListeViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default)
    {
        return await _db.UzmanlikAlanlari
            .AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new UzmanlikAlaniListeViewModel
            {
                Id = u.Id,
                Ad = u.Ad,
                VeterinerSayisi = u.Veterinerler.Count
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<UzmanlikAlaniListeViewModel?> GetirAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.UzmanlikAlanlari
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UzmanlikAlaniListeViewModel
            {
                Id = u.Id,
                Ad = u.Ad,
                VeterinerSayisi = u.Veterinerler.Count
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> OlusturAsync(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken = default)
    {
        var ad = model.Ad?.Trim() ?? string.Empty;
        if (ad.Length < 2)
        {
            return Sonuc<int>.Basarisiz("Uzmanlık alanı adı en az 2 karakter olmalıdır.");
        }

        var mevcut = await _db.UzmanlikAlanlari
            .AsNoTracking()
            .AnyAsync(u => u.Ad.ToLower() == ad.ToLower(), cancellationToken);

        if (mevcut)
        {
            return Sonuc<int>.Basarisiz("Bu uzmanlık alanı zaten kayıtlı.");
        }

        var varlik = new UzmanlikAlani { Ad = ad };
        _db.UzmanlikAlanlari.Add(varlik);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(varlik.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> GuncelleAsync(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken = default)
    {
        var ad = model.Ad?.Trim() ?? string.Empty;
        if (ad.Length < 2)
        {
            return Sonuc<bool>.Basarisiz("Uzmanlık alanı adı en az 2 karakter olmalıdır.");
        }

        var varlik = await _db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Id == model.Id, cancellationToken);
        if (varlik is null)
        {
            return Sonuc<bool>.Basarisiz("Uzmanlık alanı bulunamadı.");
        }

        var ayniAdVar = await _db.UzmanlikAlanlari
            .AsNoTracking()
            .AnyAsync(u => u.Id != model.Id && u.Ad.ToLower() == ad.ToLower(), cancellationToken);

        if (ayniAdVar)
        {
            return Sonuc<bool>.Basarisiz("Bu isimde başka bir uzmanlık alanı zaten kayıtlı.");
        }

        varlik.Ad = ad;
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> SilAsync(int id, CancellationToken cancellationToken = default)
    {
        var varlik = await _db.UzmanlikAlanlari.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (varlik is null)
        {
            return Sonuc<bool>.Basarisiz("Uzmanlık alanı bulunamadı.");
        }

        _db.UzmanlikAlanlari.Remove(varlik);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }
}
