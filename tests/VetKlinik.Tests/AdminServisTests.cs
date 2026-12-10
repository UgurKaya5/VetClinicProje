using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Tests;

public class AdminServisTests
{
    private static async Task<(SqliteConnection Connection, AppDbContext Context)> InMemoryDbOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        await context.Database.MigrateAsync();
        await SeedData.InitializeAsync(context);
        return (connection, context);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(495)]
    public async Task HizmetOlustur_Sure15KatiVeyaAralikDisiIse_Reddedilir(int sureDakika)
    {
        var (connection, db) = await InMemoryDbOlusturAsync();
        await using (connection)
        await using (db)
        {
            var service = new HizmetService(db);

            var sonuc = await service.OlusturAsync(new HizmetFormViewModel
            {
                Ad = "Test Hizmeti",
                SureDakika = sureDakika,
                Ucret = 500m,
                Aktif = true
            });

            Assert.False(sonuc.Basarili);
            Assert.NotNull(sonuc.Hata);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public async Task HizmetOlustur_UcretSifirVeyaNegatifIse_Reddedilir(decimal ucret)
    {
        var (connection, db) = await InMemoryDbOlusturAsync();
        await using (connection)
        await using (db)
        {
            var service = new HizmetService(db);

            var sonuc = await service.OlusturAsync(new HizmetFormViewModel
            {
                Ad = "Ücretsiz Test",
                SureDakika = 30,
                Ucret = ucret,
                Aktif = true
            });

            Assert.False(sonuc.Basarili);
        }
    }

    [Fact]
    public async Task HizmetSil_RandevusuVarsaSilmezPasifeAlir_YoksaSiler()
    {
        var (connection, db) = await InMemoryDbOlusturAsync();
        await using (connection)
        await using (db)
        {
            var service = new HizmetService(db);

            var randevusuz = await service.OlusturAsync(new HizmetFormViewModel
            {
                Ad = "Ultrason Kontrolü",
                SureDakika = 45,
                Ucret = 1200m,
                Aktif = true
            });
            Assert.True(randevusuz.Basarili);

            var silmeSonuc = await service.SilVeyaPasifeAlAsync(randevusuz.Veri);
            Assert.True(silmeSonuc.Basarili);
            Assert.False(silmeSonuc.Veri!.PasifeAlindi);
            Assert.Null(await db.Hizmetler.FindAsync(randevusuz.Veri));

            // Şimdi randevusu olan bir hizmet oluşturup silmeyi dene
            var hizmet = await db.Hizmetler.FirstAsync();
            var uye = new AppUser { Id = "uye-test", UserName = "u@test.com", Email = "u@test.com", AdSoyad = "Test Üye" };
            var hayvan = new EvcilHayvan
            {
                SahipId = uye.Id,
                Ad = "Boncuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateOnly(2024, 1, 1),
                Kilo = 3.5m
            };
            var hekim = new Veteriner { AdSoyad = "Dr. Test", Unvan = "Hekim", Aktif = true };
            db.Users.Add(uye);
            db.EvcilHayvanlar.Add(hayvan);
            db.Veterinerler.Add(hekim);
            await db.SaveChangesAsync();

            db.Randevular.Add(new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = hekim.Id,
                HizmetId = hizmet.Id,
                Baslangic = new DateTime(2026, 12, 12, 10, 0, 0),
                Bitis = new DateTime(2026, 12, 12, 10, 30, 0),
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var pasifeSonuc = await service.SilVeyaPasifeAlAsync(hizmet.Id);
            Assert.True(pasifeSonuc.Basarili);
            Assert.True(pasifeSonuc.Veri!.PasifeAlindi);
            Assert.Contains("pasife", pasifeSonuc.Veri.Mesaj, StringComparison.OrdinalIgnoreCase);

            var guncelHizmet = await db.Hizmetler.AsNoTracking().SingleAsync(h => h.Id == hizmet.Id);
            Assert.False(guncelHizmet.Aktif);
        }
    }

    [Fact]
    public async Task UzmanlikAlani_MukerrerAdReddedilir_CrudCalisir()
    {
        var (connection, db) = await InMemoryDbOlusturAsync();
        await using (connection)
        await using (db)
        {
            var service = new UzmanlikAlaniService(db);

            var ekle = await service.OlusturAsync(new UzmanlikAlaniFormViewModel { Ad = "Kardiyoloji" });
            Assert.True(ekle.Basarili);

            var mukerrer = await service.OlusturAsync(new UzmanlikAlaniFormViewModel { Ad = "kardiyoloji" });
            Assert.False(mukerrer.Basarili);

            var guncelle = await service.GuncelleAsync(new UzmanlikAlaniFormViewModel { Id = ekle.Veri, Ad = "Kardiyoloji ve EKG" });
            Assert.True(guncelle.Basarili);

            var sil = await service.SilAsync(ekle.Veri);
            Assert.True(sil.Basarili);
            Assert.Null(await service.GetirAsync(ekle.Veri));
        }
    }

    [Fact]
    public async Task CalismaSaati_AcikGundeKapanisAcilistanBuyukOlmali()
    {
        var (connection, db) = await InMemoryDbOlusturAsync();
        await using (connection)
        await using (db)
        {
            var service = new CalismaSaatiService(db);
            var form = await service.TumunuGetirAsync();

            Assert.Equal(7, form.Gunler.Count);
            Assert.Equal(DayOfWeek.Monday, form.Gunler[0].Gun);
            Assert.Equal(DayOfWeek.Sunday, form.Gunler[6].Gun);

            // Pazartesi için geçersiz saat (kapanış <= açılış)
            form.Gunler[0].Acilis = new TimeOnly(18, 0);
            form.Gunler[0].Kapanis = new TimeOnly(9, 0);
            form.Gunler[0].KapaliMi = false;

            var hataliSonuc = await service.TopluGuncelleAsync(form);
            Assert.False(hataliSonuc.Basarili);
            Assert.Contains("Pazartesi", hataliSonuc.Hata);

            // Düzeltip kaydet
            form.Gunler[0].Acilis = new TimeOnly(8, 30);
            form.Gunler[0].Kapanis = new TimeOnly(19, 0);
            var gecerliSonuc = await service.TopluGuncelleAsync(form);
            Assert.True(gecerliSonuc.Basarili);

            var guncel = await service.TumunuGetirAsync();
            Assert.Equal(new TimeOnly(8, 30), guncel.Gunler[0].Acilis);
            Assert.Equal(new TimeOnly(19, 0), guncel.Gunler[0].Kapanis);
        }
    }
}
