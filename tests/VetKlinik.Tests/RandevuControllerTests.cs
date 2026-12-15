using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Controllers;
using VetKlinik.Web.Controllers.Api;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;
using AdminRandevuController = VetKlinik.Web.Areas.Admin.Controllers.RandevuController;

namespace VetKlinik.Tests;

public class RandevuControllerTests
{
    private sealed class SahteCurrentUser(string kullaniciId, bool adminMi = false, int? veterinerId = null) : ICurrentUserService
    {
        public string? KullaniciId => kullaniciId;
        public string? Eposta => $"{kullaniciId}@test.com";
        public bool GirisYaptiMi => true;
        public bool AdminMi => adminMi;
        public bool VeterinerMi => veterinerId.HasValue;
        public bool UyeMi => !adminMi && !veterinerId.HasValue;
        public bool RoldeMi(string rol) => false;
        public Task<int?> VeterinerIdGetirAsync(CancellationToken cancellationToken = default) => Task.FromResult(veterinerId);
    }

    private static async Task<(SqliteConnection Connection, AppDbContext Db, int HizmetId, int VetId, int HayvanAId, int HayvanBId)> OrtamKurAsync()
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
            new AppUser { Id = "uye-b", UserName = "b@test.com", Email = "b@test.com", AdSoyad = "Üye B" }
        );

        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Genel Muayene");
        var vet = new Veteriner
        {
            AdSoyad = "Dr. Selin Arslan",
            Unvan = "Veteriner Hekim",
            Aktif = true,
            Hizmetler = [muayene],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var hayvanA = new EvcilHayvan
        {
            SahipId = "uye-a",
            Ad = "Mırmır",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 4, 1),
            Kilo = 3.8m
        };

        var hayvanB = new EvcilHayvan
        {
            SahipId = "uye-b",
            Ad = "Poyraz",
            Tur = "Köpek",
            Irk = "Terrier",
            DogumTarihi = new DateOnly(2022, 6, 1),
            Kilo = 8.4m
        };

        db.Veterinerler.Add(vet);
        db.EvcilHayvanlar.AddRange(hayvanA, hayvanB);
        await db.SaveChangesAsync();

        return (connection, db, muayene.Id, vet.Id, hayvanA.Id, hayvanB.Id);
    }

    [Fact]
    public async Task MusaitlikApi_GecerliIstekte200_GecersizHizmette400ProblemDetailsDoner()
    {
        var (connection, db, hizmetId, _, _, _) = await OrtamKurAsync();
        await using (connection)
        await using (db)
        {
            var controller = new MusaitlikController(new MusaitlikService(db));

            // Geçersiz hizmetId → 400 ProblemDetails
            var gecersiz = await controller.UygunSaatler(0, new DateOnly(2026, 12, 21));
            var objectResult = Assert.IsType<ObjectResult>(gecersiz.Result);
            Assert.Equal(StatusCodes.Status400BadRequest, objectResult.StatusCode);
            Assert.IsType<ProblemDetails>(objectResult.Value);

            // Geçerli gelecek Pazartesi → 200 OK + GunlukMusaitlikDto
            var gecerli = await controller.UygunSaatler(hizmetId, new DateOnly(2026, 12, 21));
            var ok = Assert.IsType<OkObjectResult>(gecerli.Result);
            var dto = Assert.IsType<GunlukMusaitlikDto>(ok.Value);
            Assert.Equal(hizmetId, dto.HizmetId);
            Assert.False(dto.KlinikKapaliMi);
            Assert.Single(dto.Hekimler);
            Assert.NotEmpty(dto.Hekimler[0].Saatler);
        }
    }

    [Fact]
    public async Task RandevuControllerDetay_SahibineView_BaskaUyeye404Doner()
    {
        var (connection, db, hizmetId, vetId, _, hayvanBId) = await OrtamKurAsync();
        await using (connection)
        await using (db)
        {
            var musaitlik = new MusaitlikService(db);
            var randevuService = new RandevuService(db, musaitlik);

            var olustur = await randevuService.OlusturAsync(
                new RandevuOlusturIstegi(hayvanBId, hizmetId, vetId, new DateTime(2026, 12, 21, 10, 0, 0)),
                "uye-b",
                simdi: new DateTime(2026, 12, 14, 8, 0, 0));
            Assert.True(olustur.Basarili);

            // Üye A başkasının randevusuna erişmeye çalışınca 404 alır
            var controllerA = new RandevuController(
                randevuService,
                null!,
                null!,
                new SahteCurrentUser("uye-a"));
            var sonucA = await controllerA.Detay(olustur.Veri!.Id, CancellationToken.None);
            Assert.IsType<NotFoundResult>(sonucA);

            // Üye B kendi randevusunu görür
            var controllerB = new RandevuController(
                randevuService,
                null!,
                null!,
                new SahteCurrentUser("uye-b"));
            var sonucB = await controllerB.Detay(olustur.Veri.Id, CancellationToken.None);
            var view = Assert.IsType<ViewResult>(sonucB);
            var model = Assert.IsType<RandevuDto>(view.Model);
            Assert.Equal("Poyraz", model.HayvanAdi);
        }
    }

    private sealed class SahteTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    [Fact]
    public async Task VeterinerPanel_YalnizcaKendiRandevusunuGorurVeBaskaHekimTamamlaAcamaz()
    {
        var (connection, db, hizmetId, vet1Id, hayvanAId, _) = await OrtamKurAsync();
        await using (connection)
        await using (db)
        {
            var musaitlik = new MusaitlikService(db);
            var randevuService = new RandevuService(db, musaitlik);

            var olustur = await randevuService.OlusturAsync(
                new RandevuOlusturIstegi(hayvanAId, hizmetId, vet1Id, new DateTime(2026, 12, 21, 10, 0, 0)),
                "uye-a",
                simdi: new DateTime(2026, 12, 14, 8, 0, 0));
            Assert.True(olustur.Basarili);

            // Başka bir hekim (vetId = 999) Vet1'in randevusunun Tamamla sayfasını açamaz → 404
            var baskaVetPanel = new VeterinerPanelController(randevuService, new SahteCurrentUser("vet-2", veterinerId: 999))
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new SahteTempDataProvider())
            };
            var baskaTamamla = await baskaVetPanel.Tamamla(olustur.Veri!.Id);
            Assert.IsType<NotFoundResult>(baskaTamamla);

            // Vet1 kendi panelinde Bekleyenler sekmesinde 1 randevu görür ve onaylayabilir
            var vet1Panel = new VeterinerPanelController(randevuService, new SahteCurrentUser("vet-1", veterinerId: vet1Id))
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new SahteTempDataProvider())
            };
            var index = Assert.IsType<ViewResult>(await vet1Panel.Index("bekleyen"));
            var vm = Assert.IsType<VeterinerPanelViewModel>(index.Model);
            Assert.Single(vm.Bekleyenler);

            var onaySonuc = await vet1Panel.Onayla(olustur.Veri.Id, "bekleyen");
            Assert.IsType<RedirectToActionResult>(onaySonuc);

            var guncel = await randevuService.DetayGetirAsync(olustur.Veri.Id, "vet-1", veterinerId: vet1Id);
            Assert.Equal(RandevuDurumu.Onaylandi, guncel!.Durum);
        }
    }

    [Fact]
    public async Task AdminRandevuController_OnaylaReddetVeSilCalisir()
    {
        var (connection, db, hizmetId, vetId, hayvanAId, hayvanBId) = await OrtamKurAsync();
        await using (connection)
        await using (db)
        {
            var musaitlik = new MusaitlikService(db);
            var randevuService = new RandevuService(db, musaitlik);

            var r1 = await randevuService.OlusturAsync(
                new RandevuOlusturIstegi(hayvanAId, hizmetId, vetId, new DateTime(2026, 12, 21, 10, 0, 0)),
                "uye-a",
                simdi: new DateTime(2026, 12, 14, 8, 0, 0));
            var r2 = await randevuService.OlusturAsync(
                new RandevuOlusturIstegi(hayvanBId, hizmetId, vetId, new DateTime(2026, 12, 21, 11, 0, 0)),
                "uye-b",
                simdi: new DateTime(2026, 12, 14, 8, 0, 0));
            Assert.True(r1.Basarili && r2.Basarili);

            var adminController = new AdminRandevuController(
                randevuService,
                null!,
                null!,
                new SahteCurrentUser("admin-1", adminMi: true))
            {
                TempData = new TempDataDictionary(new DefaultHttpContext(), new SahteTempDataProvider())
            };

            // Admin r1'i reddeder (zorunlu neden ile)
            await adminController.Reddet(r1.Veri!.Id, "Hekim izinli");
            var r1Detay = await randevuService.DetayGetirAsync(r1.Veri.Id, "admin-1", adminMi: true);
            Assert.Equal(RandevuDurumu.Reddedildi, r1Detay!.Durum);
            Assert.Equal("Hekim izinli", r1Detay.RedNedeni);

            // Admin r2'yi siler
            await adminController.SilOnay(r2.Veri!.Id);
            Assert.Null(await randevuService.DetayGetirAsync(r2.Veri.Id, "admin-1", adminMi: true));
        }
    }
}
