using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Tests;

public class EvcilHayvanVeAsiTests
{
    private sealed class SahteWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "VetKlinik.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        public SahteWebHostEnvironment(string kok)
        {
            ContentRootPath = kok;
            WebRootPath = Path.Combine(kok, "wwwroot");
        }
    }

    private static async Task<(SqliteConnection Connection, AppDbContext Db, string TempKok, IEvcilHayvanService HayvanService, IAsiService AsiService)> OrtamOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db);

        db.Users.AddRange(
            new AppUser { Id = "uye-a", UserName = "a@test.com", Email = "a@test.com", AdSoyad = "Üye A" },
            new AppUser { Id = "uye-b", UserName = "b@test.com", Email = "b@test.com", AdSoyad = "Üye B" },
            new AppUser { Id = "admin-1", UserName = "admin@test.com", Email = "admin@test.com", AdSoyad = "Admin" }
        );
        await db.SaveChangesAsync();

        var tempKok = Path.Combine(Path.GetTempPath(), $"vetklinik-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempKok);

        var asiService = new AsiService(db);
        var hayvanService = new EvcilHayvanService(db, asiService, new SahteWebHostEnvironment(tempKok));
        return (connection, db, tempKok, hayvanService, asiService);
    }

    private static void Temizle(string klasor)
    {
        if (Directory.Exists(klasor))
        {
            Directory.Delete(klasor, recursive: true);
        }
    }

    [Fact]
    public async Task SahiplikKontrolu_AKullanicisiBNinHayvaniniGetiremezDuzenleyemezSilemez()
    {
        var (connection, db, tempKok, hayvanService, _) = await OrtamOlusturAsync();
        try
        {
            await using (connection)
            await using (db)
            {
                var ekle = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateOnly(2023, 5, 1),
                    Kilo = 4.2m
                }, "uye-b");

                Assert.True(ekle.Basarili);
                var bHayvanId = ekle.Veri;

                // A kullanıcısı B'nin hayvanını göremez, formunu açamaz, güncelleyemez, silemez
                Assert.Null(await hayvanService.DetayGetirAsync(bHayvanId, "uye-a"));
                Assert.Null(await hayvanService.FormGetirAsync(bHayvanId, "uye-a"));

                var duzenle = await hayvanService.GuncelleAsync(new EvcilHayvanFormViewModel
                {
                    Id = bHayvanId,
                    Ad = "Değiştirildi",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateOnly(2023, 5, 1),
                    Kilo = 4.5m
                }, "uye-a");
                Assert.False(duzenle.Basarili);

                var sil = await hayvanService.SilAsync(bHayvanId, "uye-a");
                Assert.False(sil.Basarili);

                // Sahibi (B) hâlâ sorunsuz görebilir ve Admin de görebilir
                Assert.NotNull(await hayvanService.DetayGetirAsync(bHayvanId, "uye-b"));
                Assert.NotNull(await hayvanService.DetayGetirAsync(bHayvanId, "admin-1", adminMi: true));
            }
        }
        finally
        {
            Temizle(tempKok);
        }
    }

    [Fact]
    public async Task EvcilHayvanValidation_GelecekTarihKiloTurVeFotografKurallariCalisir()
    {
        var (connection, db, tempKok, hayvanService, _) = await OrtamOlusturAsync();
        try
        {
            await using (connection)
            await using (db)
            {
                // Gelecek doğum tarihi
                var gelecekTarih = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Minnoş",
                    Tur = "Kedi",
                    Irk = "Van",
                    DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(5)),
                    Kilo = 3m
                }, "uye-a");
                Assert.False(gelecekTarih.Basarili);

                // Geçersiz kilo
                var gecersizKilo = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Minnoş",
                    Tur = "Kedi",
                    Irk = "Van",
                    DogumTarihi = new DateOnly(2023, 1, 1),
                    Kilo = 250m
                }, "uye-a");
                Assert.False(gecersizKilo.Basarili);

                // Geçersiz tür
                var gecersizTur = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Minnoş",
                    Tur = "Dinozor",
                    Irk = "T-Rex",
                    DogumTarihi = new DateOnly(2023, 1, 1),
                    Kilo = 5m
                }, "uye-a");
                Assert.False(gecersizTur.Basarili);

                // Yasaklı dosya uzantısı (.exe)
                using var exeStream = new MemoryStream(new byte[64]);
                var exeDosya = new FormFile(exeStream, 0, exeStream.Length, "Fotograf", "zararli.exe");
                var yasakUzanti = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Minnoş",
                    Tur = "Kedi",
                    Irk = "Van",
                    DogumTarihi = new DateOnly(2023, 1, 1),
                    Kilo = 3.5m,
                    Fotograf = exeDosya
                }, "uye-a");
                Assert.False(yasakUzanti.Basarili);

                // Sahte uzantılı görsel (uzantısı .jpg ama içeriği düz metin — magic byte engeli)
                using var sahteJpgStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("bu gercek bir jpeg degil"));
                var sahteJpgDosya = new FormFile(sahteJpgStream, 0, sahteJpgStream.Length, "Fotograf", "sahte.jpg");
                var sahteSonuc = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Minnoş",
                    Tur = "Kedi",
                    Irk = "Van",
                    DogumTarihi = new DateOnly(2023, 1, 1),
                    Kilo = 3.5m,
                    Fotograf = sahteJpgDosya
                }, "uye-a");
                Assert.False(sahteSonuc.Basarili);

                // Geçerli PNG fotoğraf yüklemesi + GUID dosya adı + silince dosya temizliği
                using var pngStream = new MemoryStream(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
                var pngDosya = new FormFile(pngStream, 0, pngStream.Length, "Fotograf", "pamuk.png");
                var basarili = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Boncuk",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateOnly(2023, 1, 1),
                    Kilo = 3.5m,
                    Fotograf = pngDosya
                }, "uye-a");

                Assert.True(basarili.Basarili);
                var detay = await hayvanService.DetayGetirAsync(basarili.Veri, "uye-a");
                Assert.NotNull(detay?.FotografYolu);
                Assert.StartsWith("/uploads/", detay!.FotografYolu);
                Assert.EndsWith(".png", detay.FotografYolu);
                Assert.DoesNotContain("pamuk", detay.FotografYolu);

                var diskYolu = Path.Combine(tempKok, "wwwroot", "uploads", Path.GetFileName(detay.FotografYolu!));
                Assert.True(File.Exists(diskYolu));

                var sil = await hayvanService.SilAsync(basarili.Veri, "uye-a");
                Assert.True(sil.Basarili);
                Assert.False(File.Exists(diskYolu));
            }
        }
        finally
        {
            Temizle(tempKok);
        }
    }

    [Fact]
    public async Task AsiTakvimi_GecmisVeYaklasanDogruAyrilirVeTariheGoreSiralanir()
    {
        var (connection, db, tempKok, hayvanService, asiService) = await OrtamOlusturAsync();
        try
        {
            await using (connection)
            await using (db)
            {
                var hayvanSonuc = await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Karabaş",
                    Tur = "Köpek",
                    Irk = "Golden",
                    DogumTarihi = new DateOnly(2022, 4, 15),
                    Kilo = 24m
                }, "uye-a");
                var hayvanId = hayvanSonuc.Veri;
                var bugun = new DateOnly(2026, 12, 12);

                // 1) Süresi geçmiş sonraki doz
                await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = hayvanId,
                    AsiAdi = "İç Parazit",
                    YapildigiTarih = new DateOnly(2026, 6, 1),
                    SonrakiDozTarihi = new DateOnly(2026, 11, 1)
                }, "admin-1", adminMi: true, bugun: bugun);

                // 2) 30 günden daha uzak yaklaşan doz
                await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = hayvanId,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = new DateOnly(2026, 10, 1),
                    SonrakiDozTarihi = new DateOnly(2027, 10, 1)
                }, "admin-1", adminMi: true, bugun: bugun);

                // 3) 10 gün içinde yaklaşan doz (sıralamada önce gelmeli!)
                await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = hayvanId,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = new DateOnly(2026, 11, 20),
                    SonrakiDozTarihi = new DateOnly(2026, 12, 22)
                }, "admin-1", adminMi: true, bugun: bugun);

                var takvimSonuc = await asiService.TakvimGetirAsync(hayvanId, "uye-a", bugun: bugun);
                Assert.True(takvimSonuc.Basarili);
                var takvim = takvimSonuc.Veri!;

                Assert.Equal(3, takvim.Gecmis.Count);
                Assert.Equal(2, takvim.Yaklasan.Count);

                // Yaklaşanlar SonrakiDozTarihi artan sırada
                Assert.Equal("Karma Aşı", takvim.Yaklasan[0].AsiAdi);
                Assert.True(takvim.Yaklasan[0].YaklasiyorMu);
                Assert.False(takvim.Yaklasan[0].SuresiGectiMi);

                Assert.Equal("Kuduz Aşısı", takvim.Yaklasan[1].AsiAdi);
                Assert.False(takvim.Yaklasan[1].YaklasiyorMu);

                // Süresi geçmiş aşı yalnızca geçmişte ve SuresiGectiMi = true
                var suresiGecmis = takvim.Gecmis.Single(a => a.AsiAdi == "İç Parazit");
                Assert.True(suresiGecmis.SuresiGectiMi);
            }
        }
        finally
        {
            Temizle(tempKok);
        }
    }

    [Fact]
    public async Task AsiYetkiVeValidation_UyeBaskasiniGoremezVeterinerYalnizcaRandevuluHayvaniYonetir()
    {
        var (connection, db, tempKok, hayvanService, asiService) = await OrtamOlusturAsync();
        try
        {
            await using (connection)
            await using (db)
            {
                var h1 = (await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Maviş",
                    Tur = "Kuş",
                    Irk = "Muhabbet",
                    DogumTarihi = new DateOnly(2024, 1, 1),
                    Kilo = 0.2m
                }, "uye-a")).Veri;

                var h2 = (await hayvanService.OlusturAsync(new EvcilHayvanFormViewModel
                {
                    Ad = "Tarçın",
                    Tur = "Kedi",
                    Irk = "British",
                    DogumTarihi = new DateOnly(2023, 6, 1),
                    Kilo = 4.5m
                }, "uye-b")).Veri;

                var hekim = new Veteriner { AdSoyad = "Dr. Selin", Unvan = "Hekim", Aktif = true };
                db.Veterinerler.Add(hekim);
                await db.SaveChangesAsync();

                var hizmet = await db.Hizmetler.FirstAsync();
                db.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = h1,
                    VeterinerId = hekim.Id,
                    HizmetId = hizmet.Id,
                    Baslangic = new DateTime(2026, 12, 15, 10, 0, 0),
                    Bitis = new DateTime(2026, 12, 15, 10, 30, 0),
                    SureDakika = hizmet.SureDakika,
                    Ucret = hizmet.Ucret,
                    Durum = RandevuDurumu.Onaylandi,
                    OlusturmaTarihi = DateTime.UtcNow
                });
                await db.SaveChangesAsync();

                var bugun = new DateOnly(2026, 12, 12);

                // Validation: sonraki doz <= yapıldığı tarih reddedilir; gelecek yapıldığı tarih reddedilir
                var gecersizDoz = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h1,
                    AsiAdi = "Karma",
                    YapildigiTarih = new DateOnly(2026, 12, 10),
                    SonrakiDozTarihi = new DateOnly(2026, 12, 10)
                }, "admin-1", adminMi: true, bugun: bugun);
                Assert.False(gecersizDoz.Basarili);

                var gelecekYapildi = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h1,
                    AsiAdi = "Karma",
                    YapildigiTarih = new DateOnly(2026, 12, 20)
                }, "admin-1", adminMi: true, bugun: bugun);
                Assert.False(gelecekYapildi.Basarili);

                // Üye aşı ekleyemez ve başkasının takvimini göremez
                var uyeEkle = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h1,
                    AsiAdi = "Kuduz",
                    YapildigiTarih = new DateOnly(2026, 12, 10)
                }, "uye-a", adminMi: false, veterinerId: null, bugun: bugun);
                Assert.False(uyeEkle.Basarili);

                var baskaTakvim = await asiService.TakvimGetirAsync(h2, "uye-a", bugun: bugun);
                Assert.False(baskaTakvim.Basarili);

                // Veteriner randevusu olan h1'e aşı ekleyebilir ve takvimini görebilir
                var vetEkleH1 = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h1,
                    AsiAdi = "Kuduz",
                    YapildigiTarih = new DateOnly(2026, 12, 10),
                    SonrakiDozTarihi = new DateOnly(2027, 12, 10)
                }, "vet-user", adminMi: false, veterinerId: hekim.Id, bugun: bugun);
                Assert.True(vetEkleH1.Basarili);
                Assert.True((await asiService.TakvimGetirAsync(h1, "vet-user", veterinerId: hekim.Id, bugun: bugun)).Basarili);

                // Veteriner randevusu OLMAYAN h2'ye erişemez ve aşı ekleyemez
                Assert.False((await asiService.TakvimGetirAsync(h2, "vet-user", veterinerId: hekim.Id, bugun: bugun)).Basarili);
                var vetEkleH2 = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h2,
                    AsiAdi = "Kuduz",
                    YapildigiTarih = new DateOnly(2026, 12, 10)
                }, "vet-user", adminMi: false, veterinerId: hekim.Id, bugun: bugun);
                Assert.False(vetEkleH2.Basarili);

                // Yalnızca Reddedildi randevusu olan hayvana da veteriner aşı ekleyemez
                db.Randevular.Add(new Randevu
                {
                    EvcilHayvanId = h2,
                    VeterinerId = hekim.Id,
                    HizmetId = hizmet.Id,
                    Baslangic = new DateTime(2026, 12, 16, 10, 0, 0),
                    Bitis = new DateTime(2026, 12, 16, 10, 30, 0),
                    SureDakika = hizmet.SureDakika,
                    Ucret = hizmet.Ucret,
                    Durum = RandevuDurumu.Reddedildi,
                    RedNedeni = "Uygun değil",
                    OlusturmaTarihi = DateTime.UtcNow
                });
                await db.SaveChangesAsync();

                Assert.False((await asiService.TakvimGetirAsync(h2, "vet-user", veterinerId: hekim.Id, bugun: bugun)).Basarili);
                var reddedilenVetEkle = await asiService.EkleAsync(new AsiFormViewModel
                {
                    EvcilHayvanId = h2,
                    AsiAdi = "Kuduz",
                    YapildigiTarih = new DateOnly(2026, 12, 10)
                }, "vet-user", adminMi: false, veterinerId: hekim.Id, bugun: bugun);
                Assert.False(reddedilenVetEkle.Basarili);
            }
        }
        finally
        {
            Temizle(tempKok);
        }
    }
}
