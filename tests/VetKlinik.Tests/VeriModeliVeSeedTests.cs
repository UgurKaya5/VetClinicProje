using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Tests;

public class VeriModeliVeSeedTests
{
    private static async Task<(SqliteConnection Connection, AppDbContext Context)> InMemoryContextOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        await context.Database.MigrateAsync();
        return (connection, context);
    }

    [Fact]
    public async Task SeedData_TemelVerileriEklerVeTekrardaCogaltmaz()
    {
        var (connection, context) = await InMemoryContextOlusturAsync();
        await using (connection)
        await using (context)
        {
            await SeedData.InitializeAsync(context);
            await SeedData.InitializeAsync(context);

            var saatler = await context.CalismaSaatleri.AsNoTracking().ToListAsync();
            var hizmetler = await context.Hizmetler.AsNoTracking().ToListAsync();
            var uzmanliklar = await context.UzmanlikAlanlari.AsNoTracking().ToListAsync();

            Assert.Equal(7, saatler.Count);
            Assert.True(saatler.Single(s => s.Gun == DayOfWeek.Sunday).KapaliMi);
            Assert.All(saatler.Where(s => s.Gun != DayOfWeek.Sunday), s =>
            {
                Assert.False(s.KapaliMi);
                Assert.Equal(new TimeOnly(9, 0), s.Acilis);
                Assert.Equal(new TimeOnly(18, 0), s.Kapanis);
            });

            Assert.Equal(6, hizmetler.Count);
            Assert.Equal(4, uzmanliklar.Count);
        }
    }

    [Fact]
    public async Task RandevuVarken_HizmetSilinemez_RestrictCalisir()
    {
        var (connection, context) = await InMemoryContextOlusturAsync();
        await using (connection)
        await using (context)
        {
            await SeedData.InitializeAsync(context);

            var sahip = new AppUser { Id = "uye-1", UserName = "uye@example.com", Email = "uye@example.com" };
            var hayvan = new EvcilHayvan
            {
                SahipId = sahip.Id,
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "Tekir",
                DogumTarihi = new DateOnly(2023, 5, 10),
                Kilo = 4.25m
            };
            var hekim = new Veteriner
            {
                AdSoyad = "Dr. Ayşe Karahan",
                Unvan = "Veteriner Hekim",
                Aktif = true
            };
            var hizmet = await context.Hizmetler.FirstAsync();

            context.Users.Add(sahip);
            context.EvcilHayvanlar.Add(hayvan);
            context.Veterinerler.Add(hekim);
            await context.SaveChangesAsync();

            context.Randevular.Add(new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = hekim.Id,
                HizmetId = hizmet.Id,
                Baslangic = new DateTime(2026, 12, 10, 10, 0, 0),
                Bitis = new DateTime(2026, 12, 10, 10, 30, 0),
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            context.ChangeTracker.Clear();
            var silinecekHizmet = await context.Hizmetler.FindAsync(hizmet.Id);
            Assert.NotNull(silinecekHizmet);

            context.Hizmetler.Remove(silinecekHizmet);
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
    }
}
