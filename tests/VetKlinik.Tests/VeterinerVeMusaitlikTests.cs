using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Tests;

public class VeterinerVeMusaitlikTests
{
    private static async Task<(SqliteConnection Connection, ServiceProvider Provider)> OrtamOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
        services.AddIdentityCore<AppUser>(options =>
        {
            options.Password.RequiredLength = 3;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<AppDbContext>();

        services.AddScoped<ICalismaSaatiService, CalismaSaatiService>();
        services.AddScoped<IVeterinerService, VeterinerService>();

        var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await SeedData.SeedIdentityAsync(roleManager, userManager);

        return (connection, provider);
    }

    private static async Task<int> BasitVeterinerEkleAsync(IVeterinerService service)
    {
        var sonuc = await service.OlusturAsync(new VeterinerFormViewModel
        {
            AdSoyad = "Dr. Ayşe Karahan",
            Unvan = "İç Hastalıkları Uzmanı",
            Aktif = true
        });
        Assert.True(sonuc.Basarili);
        return sonuc.Veri;
    }

    [Fact]
    public async Task MusaitlikEkle_KapaliGuneEklenemez()
    {
        var (connection, provider) = await OrtamOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IVeterinerService>();
            var vetId = await BasitVeterinerEkleAsync(service);

            // SeedData'da Pazar kapalı
            var sonuc = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Sunday,
                Baslangic = new TimeOnly(10, 0),
                Bitis = new TimeOnly(14, 0)
            });

            Assert.False(sonuc.Basarili);
            Assert.Contains("kapalı", sonuc.Hata, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task MusaitlikEkle_KlinikSaatleriDisinaCikamaz()
    {
        var (connection, provider) = await OrtamOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IVeterinerService>();
            var vetId = await BasitVeterinerEkleAsync(service);

            // SeedData'da Pazartesi 09:00-18:00
            var erken = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Monday,
                Baslangic = new TimeOnly(8, 0),
                Bitis = new TimeOnly(12, 0)
            });

            var gec = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Monday,
                Baslangic = new TimeOnly(14, 0),
                Bitis = new TimeOnly(19, 0)
            });

            Assert.False(erken.Basarili);
            Assert.False(gec.Basarili);
        }
    }

    [Fact]
    public async Task MusaitlikEkle_AyniGunCakisanAralikReddedilir_UcUcaBitisikKabulEdilir()
    {
        var (connection, provider) = await OrtamOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IVeterinerService>();
            var vetId = await BasitVeterinerEkleAsync(service);

            var ilk = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Tuesday,
                Baslangic = new TimeOnly(9, 0),
                Bitis = new TimeOnly(12, 0)
            });
            Assert.True(ilk.Basarili);

            // Kısmi çakışma (11:00-14:00)
            var cakisan = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Tuesday,
                Baslangic = new TimeOnly(11, 0),
                Bitis = new TimeOnly(14, 0)
            });
            Assert.False(cakisan.Basarili);
            Assert.Contains("çakışma", cakisan.Hata, StringComparison.OrdinalIgnoreCase);

            // Uç uca bitişik (12:00-17:00) çakışma DEĞİLDİR
            var bitisik = await service.MusaitlikEkleAsync(new MusaitlikEkleFormViewModel
            {
                VeterinerId = vetId,
                Gun = DayOfWeek.Tuesday,
                Baslangic = new TimeOnly(12, 0),
                Bitis = new TimeOnly(17, 0)
            });
            Assert.True(bitisik.Basarili);
        }
    }

    [Fact]
    public async Task VeterinerOlustur_IstegeBagliHesapVeIliskilerBaglanir()
    {
        var (connection, provider) = await OrtamOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var service = scope.ServiceProvider.GetRequiredService<IVeterinerService>();

            var hizmetIdleri = await db.Hizmetler.Take(2).Select(h => h.Id).ToListAsync();
            var uzmanlikIdleri = await db.UzmanlikAlanlari.Take(2).Select(u => u.Id).ToListAsync();

            var sonuc = await service.OlusturAsync(new VeterinerFormViewModel
            {
                AdSoyad = "Vet. Hek. Mert Demir",
                Unvan = "Cerrahi Uzmanı",
                Telefon = "0555 222 33 44",
                Aktif = true,
                SeciliHizmetIdleri = hizmetIdleri,
                SeciliUzmanlikIdleri = uzmanlikIdleri,
                HesapEposta = "mert@patican.test",
                GeciciSifre = "vet123"
            });

            Assert.True(sonuc.Basarili);

            var kullanici = await userManager.FindByEmailAsync("mert@patican.test");
            Assert.NotNull(kullanici);
            Assert.True(await userManager.IsInRoleAsync(kullanici!, Roller.Veteriner));

            var detay = await service.DetayGetirAsync(sonuc.Veri);
            Assert.NotNull(detay);
            Assert.Equal("mert@patican.test", detay!.HesapEposta);
            Assert.Equal(2, detay.Hizmetler.Count);
            Assert.Equal(2, detay.Uzmanliklar.Count);
        }
    }

    [Fact]
    public async Task VeterinerSil_RandevusuVarsaPasifeAlinir()
    {
        var (connection, provider) = await OrtamOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var service = scope.ServiceProvider.GetRequiredService<IVeterinerService>();

            var vetId = await BasitVeterinerEkleAsync(service);
            var hizmet = await db.Hizmetler.FirstAsync();
            var sahip = new AppUser { Id = "uye-vet-sil", UserName = "s@test.com", Email = "s@test.com", AdSoyad = "Sahip" };
            var hayvan = new EvcilHayvan
            {
                SahipId = sahip.Id,
                Ad = "Mırmır",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateOnly(2023, 3, 1),
                Kilo = 4m
            };
            db.Users.Add(sahip);
            db.EvcilHayvanlar.Add(hayvan);
            await db.SaveChangesAsync();

            db.Randevular.Add(new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = vetId,
                HizmetId = hizmet.Id,
                Baslangic = new DateTime(2026, 12, 14, 10, 0, 0),
                Bitis = new DateTime(2026, 12, 14, 10, 30, 0),
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var silSonuc = await service.SilVeyaPasifeAlAsync(vetId);
            Assert.True(silSonuc.Basarili);
            Assert.True(silSonuc.Veri!.PasifeAlindi);

            var guncel = await db.Veterinerler.AsNoTracking().SingleAsync(v => v.Id == vetId);
            Assert.False(guncel.Aktif);
        }
    }
}
