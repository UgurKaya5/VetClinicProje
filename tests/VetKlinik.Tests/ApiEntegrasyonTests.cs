using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Tests;

public class ApiEntegrasyonTests
{
    private sealed class VetKlinikWebFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection;

        public VetKlinikWebFactory()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("SeedDemoData", "false");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }

    private sealed record SeedVerisi(
        int Vet1Id,
        int Vet2Id,
        int MuayeneHizmetId,
        int KuduzHizmetId,
        int HayvanAId,
        int HayvanBId);

    private static async Task<SeedVerisi> TestVerisiHazirlaAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var uyeA = new AppUser { UserName = "uye.a@patican.test", Email = "uye.a@patican.test", AdSoyad = "Üye A", EmailConfirmed = true };
        var uyeB = new AppUser { UserName = "uye.b@patican.test", Email = "uye.b@patican.test", AdSoyad = "Üye B", EmailConfirmed = true };
        await userManager.CreateAsync(uyeA, "1234");
        await userManager.AddToRoleAsync(uyeA, Roller.Uye);
        await userManager.CreateAsync(uyeB, "1234");
        await userManager.AddToRoleAsync(uyeB, Roller.Uye);

        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Genel Muayene"); // 30 dk, 650 TL
        var kuduz = await db.Hizmetler.FirstAsync(h => h.Ad == "Kuduz Aşısı"); // 15 dk, 450 TL
        var cerrahi = await db.UzmanlikAlanlari.FirstAsync(u => u.Ad == "Cerrahi ve Ortopedi");
        var icHastaliklari = await db.UzmanlikAlanlari.FirstAsync(u => u.Ad == "İç Hastalıkları");

        var vet1 = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Kaya",
            Unvan = "Uzman Veteriner Hekim",
            Aktif = true,
            UzmanlikAlanlari = [cerrahi],
            Hizmetler = [muayene, kuduz],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var vet2 = new Veteriner
        {
            AdSoyad = "Dr. Kerem Şahin",
            Unvan = "Veteriner Hekim",
            Aktif = true,
            UzmanlikAlanlari = [icHastaliklari],
            Hizmetler = [muayene],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Tuesday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var hayvanA = new EvcilHayvan
        {
            SahipId = uyeA.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 5, 1),
            Kilo = 4.1m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-6)),
                    SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(15))
                }
            ]
        };

        var hayvanB = new EvcilHayvan
        {
            SahipId = uyeB.Id,
            Ad = "Karabaş",
            Tur = "Köpek",
            Irk = "Golden",
            DogumTarihi = new DateOnly(2022, 4, 1),
            Kilo = 22.5m
        };

        db.Veterinerler.AddRange(vet1, vet2);
        db.EvcilHayvanlar.AddRange(hayvanA, hayvanB);
        await db.SaveChangesAsync();

        return new SeedVerisi(vet1.Id, vet2.Id, muayene.Id, kuduz.Id, hayvanA.Id, hayvanB.Id);
    }

    private static DateOnly GelecekPazartesiBul()
    {
        var gun = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        while (gun.DayOfWeek != DayOfWeek.Monday)
        {
            gun = gun.AddDays(1);
        }

        return gun;
    }

    private static async Task GirisYapAsync(HttpClient client, string eposta, string sifre)
    {
        var girisSayfa = await client.GetAsync("/Account/Giris");
        girisSayfa.EnsureSuccessStatusCode();
        var html = await girisSayfa.Content.ReadAsStringAsync();

        var eslesme = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);
        Assert.True(eslesme.Success, "Giriş formunda CSRF token bulunamadı.");

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Eposta"] = eposta,
            ["Sifre"] = sifre,
            ["__RequestVerificationToken"] = eslesme.Groups[1].Value
        });

        var post = await client.PostAsync("/Account/Giris", form);
        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
    }

    [Fact]
    public async Task VeterinerlerVeOpenApi_HerkeseAcik200_OlmayanKayit404Doner()
    {
        using var factory = new VetKlinikWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var veri = await TestVerisiHazirlaAsync(factory);

        // OpenAPI şeması Development ortamında erişilebilir
        var openapi = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openapi.StatusCode);
        var openapiMetin = await openapi.Content.ReadAsStringAsync();
        Assert.Contains("/api/veterinerler", openapiMetin);
        Assert.Contains("/api/raporlar/hizmetler", openapiMetin);

        // Tüm aktif hekimler
        var tumListe = await client.GetFromJsonAsync<List<VeterinerApiDto>>("/api/veterinerler");
        Assert.NotNull(tumListe);
        Assert.Equal(2, tumListe!.Count);

        // Uzmanlık + hizmet filtresi (LINQ)
        var filtreli = await client.GetFromJsonAsync<List<VeterinerApiDto>>(
            $"/api/veterinerler?uzmanlik=cerrahi&hizmetId={veri.KuduzHizmetId}");
        Assert.NotNull(filtreli);
        var tek = Assert.Single(filtreli!);
        Assert.Equal("Dr. Ayşe Kaya", tek.AdSoyad);

        // Tekil veteriner detayı: 200 ve olmayan id 404
        var detayRes = await client.GetAsync($"/api/veterinerler/{veri.Vet1Id}");
        Assert.Equal(HttpStatusCode.OK, detayRes.StatusCode);
        var detay = await detayRes.Content.ReadFromJsonAsync<VeterinerApiDto>();
        Assert.Equal("Dr. Ayşe Kaya", detay!.AdSoyad);

        var olmayan = await client.GetAsync("/api/veterinerler/99999");
        Assert.Equal(HttpStatusCode.NotFound, olmayan.StatusCode);
    }

    [Fact]
    public async Task KorumaliApiUclari_OturumsuzIstekte302Degil401Doner()
    {
        using var factory = new VetKlinikWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/randevular")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/hayvanlar/1/asilar")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/raporlar/hizmetler")).StatusCode);
    }

    [Fact]
    public async Task UyeApiAkisi_201Created_400Cakisma_404Idor_403AdminRapor()
    {
        using var factory = new VetKlinikWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var veri = await TestVerisiHazirlaAsync(factory);

        await GirisYapAsync(client, "uye.a@patican.test", "1234");

        var pazartesi = GelecekPazartesiBul();

        // Müsaitlik 200 OK
        var musaitlikRes = await client.GetAsync($"/api/musaitlik?hizmetId={veri.MuayeneHizmetId}&tarih={pazartesi:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, musaitlikRes.StatusCode);

        // Yeni randevu oluşturma: 201 Created + Location başlığı
        var istek = new RandevuOlusturIstegi(
            veri.HayvanAId,
            veri.MuayeneHizmetId,
            veri.Vet1Id,
            pazartesi.ToDateTime(new TimeOnly(10, 0)),
            "API testi");

        var post = await client.PostAsJsonAsync("/api/randevular", istek);
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.NotNull(post.Headers.Location);

        var olusan = await post.Content.ReadFromJsonAsync<RandevuDto>();
        Assert.NotNull(olusan);
        Assert.Equal("Pamuk", olusan!.HayvanAdi);

        // Location adresinden 200 OK ile tekil okuma
        var detayRes = await client.GetAsync(post.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, detayRes.StatusCode);

        // Aynı saate ikinci istek: 400 BadRequest + ProblemDetails + en yakın boş saat önerisi
        var cakisan = await client.PostAsJsonAsync("/api/randevular", istek);
        Assert.Equal(HttpStatusCode.BadRequest, cakisan.StatusCode);
        var problem = await cakisan.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("dolu", problem!.Detail);
        Assert.Contains("10:30", problem.Detail);

        // Kendi randevuları: 200 OK
        var randevularim = await client.GetFromJsonAsync<List<RandevuDto>>("/api/randevular");
        Assert.NotNull(randevularim);
        Assert.Single(randevularim!);

        // Kendi hayvanının aşıları: 200 OK
        var kendiAsilari = await client.GetAsync($"/api/hayvanlar/{veri.HayvanAId}/asilar");
        Assert.Equal(HttpStatusCode.OK, kendiAsilari.StatusCode);
        var takvim = await kendiAsilari.Content.ReadFromJsonAsync<AsiTakvimiDto>();
        Assert.Single(takvim!.Gecmis);
        Assert.Single(takvim.Yaklasan);

        // Başkasının hayvanının aşıları: 404 NotFound (IDOR koruması)
        var baskasininAsilari = await client.GetAsync($"/api/hayvanlar/{veri.HayvanBId}/asilar");
        Assert.Equal(HttpStatusCode.NotFound, baskasininAsilari.StatusCode);

        // Üye admin raporuna erişemez: 403 Forbidden
        var raporYetkisiz = await client.GetAsync("/api/raporlar/hizmetler");
        Assert.Equal(HttpStatusCode.Forbidden, raporYetkisiz.StatusCode);
    }

    [Fact]
    public async Task AdminRaporApi_YalnizcaOnaylandiVeTamamlandiKayitlariniGroupByIleToplar()
    {
        using var factory = new VetKlinikWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var veri = await TestVerisiHazirlaAsync(factory);

        // Farklı durumlarda randevular ekle: yalnızca Onaylandi + Tamamlandi rapora girmeli
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var gun = new DateTime(2026, 12, 10, 10, 0, 0);

            db.Randevular.AddRange(
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanAId, VeterinerId = veri.Vet1Id, HizmetId = veri.MuayeneHizmetId,
                    Baslangic = gun, Bitis = gun.AddMinutes(30), SureDakika = 30, Ucret = 650m,
                    Durum = RandevuDurumu.Onaylandi, OlusturmaTarihi = gun.AddDays(-1)
                },
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanBId, VeterinerId = veri.Vet1Id, HizmetId = veri.MuayeneHizmetId,
                    Baslangic = gun.AddHours(1), Bitis = gun.AddHours(1).AddMinutes(30), SureDakika = 30, Ucret = 650m,
                    Durum = RandevuDurumu.Tamamlandi, OlusturmaTarihi = gun.AddDays(-1)
                },
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanAId, VeterinerId = veri.Vet1Id, HizmetId = veri.MuayeneHizmetId,
                    Baslangic = gun.AddHours(2), Bitis = gun.AddHours(2).AddMinutes(30), SureDakika = 30, Ucret = 650m,
                    Durum = RandevuDurumu.Bekliyor, OlusturmaTarihi = gun.AddDays(-1)
                },
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanBId, VeterinerId = veri.Vet1Id, HizmetId = veri.MuayeneHizmetId,
                    Baslangic = gun.AddHours(3), Bitis = gun.AddHours(3).AddMinutes(30), SureDakika = 30, Ucret = 650m,
                    Durum = RandevuDurumu.Reddedildi, RedNedeni = "Uygun değil", OlusturmaTarihi = gun.AddDays(-1)
                },
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanAId, VeterinerId = veri.Vet1Id, HizmetId = veri.KuduzHizmetId,
                    Baslangic = gun.AddHours(4), Bitis = gun.AddHours(4).AddMinutes(15), SureDakika = 15, Ucret = 450m,
                    Durum = RandevuDurumu.Tamamlandi, OlusturmaTarihi = gun.AddDays(-1)
                },
                new Randevu
                {
                    EvcilHayvanId = veri.HayvanBId, VeterinerId = veri.Vet1Id, HizmetId = veri.KuduzHizmetId,
                    Baslangic = gun.AddHours(5), Bitis = gun.AddHours(5).AddMinutes(15), SureDakika = 15, Ucret = 450m,
                    Durum = RandevuDurumu.IptalEdildi, OlusturmaTarihi = gun.AddDays(-1)
                });
            await db.SaveChangesAsync();
        }

        await GirisYapAsync(client, SeedData.VarsayilanAdminEposta, SeedData.VarsayilanAdminSifre);

        var res = await client.GetAsync("/api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var rapor = await res.Content.ReadFromJsonAsync<HizmetRaporuDto>();
        Assert.NotNull(rapor);
        Assert.Equal(3, rapor!.ToplamRandevuSayisi);
        Assert.Equal(1750m, rapor.GenelToplamCiro);
        Assert.Equal(2, rapor.Hizmetler.Count);

        var muayeneSatir = rapor.Hizmetler.First(h => h.HizmetId == veri.MuayeneHizmetId);
        Assert.Equal(2, muayeneSatir.RandevuSayisi);
        Assert.Equal(1300m, muayeneSatir.ToplamCiro);

        var kuduzSatir = rapor.Hizmetler.First(h => h.HizmetId == veri.KuduzHizmetId);
        Assert.Equal(1, kuduzSatir.RandevuSayisi);
        Assert.Equal(450m, kuduzSatir.ToplamCiro);

        // Geçersiz tarih aralığı (bitis < baslangic): 400 ProblemDetails
        var hataliAralik = await client.GetAsync("/api/raporlar/hizmetler?baslangic=2026-12-31&bitis=2026-12-01");
        Assert.Equal(HttpStatusCode.BadRequest, hataliAralik.StatusCode);
    }
}
