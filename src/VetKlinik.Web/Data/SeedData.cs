using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Data;

/// <summary>
/// Uygulama açılışında temel klinik verilerini ve Identity rollerini/admin hesabını idempotent olarak ekler.
/// </summary>
public static class SeedData
{
    public const string VarsayilanAdminEposta = "b201210073@sakarya.edu.tr";
    public const string VarsayilanAdminSifre = "sau";

    /// <summary>
    /// Veritabanında eksik olan başlangıç klinik kayıtlarını oluşturur.
    /// </summary>
    public static async Task InitializeAsync(AppDbContext context)
    {
        await SeedCalismaSaatleriAsync(context);
        await SeedHizmetlerAsync(context);
        await SeedUzmanlikAlanlariAsync(context);
    }

    /// <summary>
    /// Admin, Veteriner ve Uye rollerini ve varsayılan Admin kullanıcısını oluşturur.
    /// </summary>
    public static async Task SeedIdentityAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<AppUser> userManager,
        IConfiguration? configuration = null)
    {
        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var adminEposta = configuration?["AdminSeed:Email"] ?? VarsayilanAdminEposta;
        var adminSifre = configuration?["AdminSeed:Password"] ?? VarsayilanAdminSifre;

        var admin = await userManager.FindByEmailAsync(adminEposta);
        if (admin is null)
        {
            admin = new AppUser
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Uğur Kaya",
                Telefon = "0264 555 01 42",
                PhoneNumber = "0264 555 01 42",
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(admin, adminSifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin kullanıcısı oluşturulamadı: {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }

    private static async Task SeedCalismaSaatleriAsync(AppDbContext context)
    {
        if (await context.CalismaSaatleri.AnyAsync())
        {
            return;
        }

        var gunler = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        };

        var saatler = gunler.Select(gun => new CalismaSaati
        {
            Gun = gun,
            Acilis = gun == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(9, 0),
            Kapanis = gun == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(18, 0),
            KapaliMi = gun == DayOfWeek.Sunday
        });

        await context.CalismaSaatleri.AddRangeAsync(saatler);
        await context.SaveChangesAsync();
    }

    private static async Task SeedHizmetlerAsync(AppDbContext context)
    {
        if (await context.Hizmetler.AnyAsync())
        {
            return;
        }

        var hizmetler = new[]
        {
            new Hizmet
            {
                Ad = "Genel Muayene",
                Aciklama = "Kapsamlı fiziksel kontrol, ateş-nabız değerlendirmesi ve rutin sağlık taraması.",
                SureDakika = 30,
                Ucret = 650m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Kuduz Aşısı",
                Aciklama = "Yıllık zorunlu koruyucu kuduz aşısı uygulaması ve aşı karnesi kaydı.",
                SureDakika = 15,
                Ucret = 450m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Kısırlaştırma",
                Aciklama = "Operasyon öncesi muayene, steril cerrahi müdahale ve operasyon sonrası kontrol.",
                SureDakika = 120,
                Ucret = 3500m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Diş Temizliği",
                Aciklama = "Ultrasonik tartar temizliği, diş eti değerlendirmesi ve ağız sağlığı bakımı.",
                SureDakika = 60,
                Ucret = 1400m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Tıraş ve Bakım",
                Aciklama = "Irka uygun hijyenik tıraş, tırnak kesimi, kulak ve tüy bakımı.",
                SureDakika = 60,
                Ucret = 900m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Karma Aşı",
                Aciklama = "Kedi ve köpekler için temel viral enfeksiyonlara karşı koruyucu karma aşılama.",
                SureDakika = 15,
                Ucret = 550m,
                Aktif = true
            }
        };

        await context.Hizmetler.AddRangeAsync(hizmetler);
        await context.SaveChangesAsync();
    }

    private static async Task SeedUzmanlikAlanlariAsync(AppDbContext context)
    {
        if (await context.UzmanlikAlanlari.AnyAsync())
        {
            return;
        }

        var uzmanliklar = new[]
        {
            new UzmanlikAlani { Ad = "İç Hastalıkları" },
            new UzmanlikAlani { Ad = "Cerrahi ve Ortopedi" },
            new UzmanlikAlani { Ad = "Diş Sağlığı" },
            new UzmanlikAlani { Ad = "Dermatoloji ve Bakım" }
        };

        await context.UzmanlikAlanlari.AddRangeAsync(uzmanliklar);
        await context.SaveChangesAsync();
    }
}
