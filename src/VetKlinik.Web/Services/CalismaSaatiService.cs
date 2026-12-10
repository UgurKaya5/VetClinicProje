using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Kliniğin 7 günlük çalışma saatlerini yöneten servis.
/// </summary>
public class CalismaSaatiService : ICalismaSaatiService
{
    private readonly AppDbContext _db;

    private static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public CalismaSaatiService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// DayOfWeek değerinin Türkçe gün adını döner.
    /// </summary>
    public static string GunTurkceAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    /// <inheritdoc />
    public async Task<CalismaSaatleriFormViewModel> TumunuGetirAsync(CancellationToken cancellationToken = default)
    {
        var kayitlar = await _db.CalismaSaatleri
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var sozluk = kayitlar.ToDictionary(x => x.Gun);
        var satirlar = new List<CalismaSaatiSatirViewModel>(7);

        foreach (var gun in HaftaSirasi)
        {
            if (sozluk.TryGetValue(gun, out var kayit))
            {
                satirlar.Add(new CalismaSaatiSatirViewModel
                {
                    Id = kayit.Id,
                    Gun = kayit.Gun,
                    GunAdi = GunTurkceAdi(kayit.Gun),
                    Acilis = kayit.Acilis,
                    Kapanis = kayit.Kapanis,
                    KapaliMi = kayit.KapaliMi
                });
            }
        }

        return new CalismaSaatleriFormViewModel { Gunler = satirlar };
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> TopluGuncelleAsync(CalismaSaatleriFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (model.Gunler is null || model.Gunler.Count != 7)
        {
            return Sonuc<bool>.Basarisiz("Haftanın 7 günü eksiksiz gönderilmelidir.");
        }

        foreach (var satir in model.Gunler)
        {
            if (!satir.KapaliMi && satir.Kapanis <= satir.Acilis)
            {
                return Sonuc<bool>.Basarisiz(
                    $"{GunTurkceAdi(satir.Gun)} günü için kapanış saati açılış saatinden büyük olmalıdır.");
            }
        }

        var mevcutlar = await _db.CalismaSaatleri.ToDictionaryAsync(x => x.Gun, cancellationToken);
        foreach (var satir in model.Gunler)
        {
            if (!mevcutlar.TryGetValue(satir.Gun, out var kayit))
            {
                return Sonuc<bool>.Basarisiz($"{GunTurkceAdi(satir.Gun)} için çalışma saati kaydı bulunamadı.");
            }

            kayit.KapaliMi = satir.KapaliMi;
            if (satir.KapaliMi)
            {
                kayit.Acilis = new TimeOnly(0, 0);
                kayit.Kapanis = new TimeOnly(0, 0);
            }
            else
            {
                kayit.Acilis = satir.Acilis;
                kayit.Kapanis = satir.Kapanis;
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }
}
