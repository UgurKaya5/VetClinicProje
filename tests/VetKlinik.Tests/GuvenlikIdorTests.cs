using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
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
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class GuvenlikIdorTests
{
    private sealed class GuvenlikWebFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection;
        private readonly bool _seedDemo;

        public GuvenlikWebFactory(bool seedDemo = false)
        {
            _seedDemo = seedDemo;
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("SeedDemoData", _seedDemo ? "true" : "false");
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

    private static async Task GirisYapAsync(HttpClient client, string eposta, string sifre)
    {
        var girisSayfa = await client.GetAsync("/Account/Giris");
        girisSayfa.EnsureSuccessStatusCode();
        var html = await girisSayfa.Content.ReadAsStringAsync();

        var eslesme = Regex.Match(
            html,
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);
        Assert.True(eslesme.Success);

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
    public async Task UyeA_UyeBninTumHayvanRandevuVeApiKayitlarinda404Alir_YetkisizPanellereGiremez()
    {
        using var factory = new GuvenlikWebFactory(seedDemo: true);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        int mertHayvanId;
        int mertRandevuId;
        int zeynepHayvanId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var boncuk = await db.EvcilHayvanlar.FirstAsync(h => h.Ad == "Boncuk");
            var pamuk = await db.EvcilHayvanlar.FirstAsync(h => h.Ad == "Pamuk");
            var boncukRandevu = await db.Randevular.FirstAsync(r => r.EvcilHayvanId == boncuk.Id);

            mertHayvanId = boncuk.Id;
            mertRandevuId = boncukRandevu.Id;
            zeynepHayvanId = pamuk.Id;
        }

        // Zeynep olarak giriş yap
        await GirisYapAsync(client, "zeynep@paticanvet.example", "1234");

        // Kendi hayvanı ve aşı karnesi erişilebilir
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/EvcilHayvan/Detay/{zeynepHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/EvcilHayvan/AsiKarnesi/{zeynepHayvanId}")).StatusCode);

        // Mert'in hayvanı ve randevusu üzerinde tam IDOR koruması (404 + Türkçe özel 404 sayfası)
        var mertDetayRes = await client.GetAsync($"/EvcilHayvan/Detay/{mertHayvanId}");
        Assert.Equal(HttpStatusCode.NotFound, mertDetayRes.StatusCode);
        var mertDetayHtml = WebUtility.HtmlDecode(await mertDetayRes.Content.ReadAsStringAsync());
        Assert.Contains("Aradığınız sayfa veya kayıt bulunamadı", mertDetayHtml);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/AsiKarnesi/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/Duzenle/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/Sil/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Randevu/Detay/{mertRandevuId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/hayvanlar/{mertHayvanId}/asilar")).StatusCode);
        var api404 = await client.GetAsync($"/api/randevular/{mertRandevuId}");
        Assert.Equal(HttpStatusCode.NotFound, api404.StatusCode);
        Assert.DoesNotContain("<!DOCTYPE html>", await api404.Content.ReadAsStringAsync());

        // Admin ve Veteriner panellerine erişim engellenir (ErisimEngellendi yönlendirmesi)
        var adminRes = await client.GetAsync("/Admin/Rapor");
        Assert.Equal(HttpStatusCode.Redirect, adminRes.StatusCode);
        Assert.Contains("ErisimEngellendi", adminRes.Headers.Location?.ToString());

        var vetRes = await client.GetAsync("/VeterinerPanel");
        Assert.Equal(HttpStatusCode.Redirect, vetRes.StatusCode);
        Assert.Contains("ErisimEngellendi", vetRes.Headers.Location?.ToString());
    }

    [Fact]
    public async Task DevelopmentDemoSeed_IdempotentCalisir_VeAdminRaporSayfasiVerileriGosterir()
    {
        using var factory = new GuvenlikWebFactory(seedDemo: true);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            // İkinci kez çağrıldığında mükerrer kayıt oluşturmamalı
            await SeedData.SeedDevelopmentDemoAsync(db, userManager);

            Assert.Equal(3, await db.Veterinerler.CountAsync());
            Assert.Equal(4, await db.EvcilHayvanlar.CountAsync());
            Assert.Equal(7, await db.Randevular.CountAsync());
        }

        await GirisYapAsync(client, SeedData.VarsayilanAdminEposta, SeedData.VarsayilanAdminSifre);

        var raporRes = await client.GetAsync("/Admin/Rapor");
        Assert.Equal(HttpStatusCode.OK, raporRes.StatusCode);
        var html = WebUtility.HtmlDecode(await raporRes.Content.ReadAsStringAsync());
        Assert.Contains("Hizmet & Ciro Raporu", html);
        Assert.Contains("Genel Muayene", html);
        Assert.Contains("Kısırlaştırma", html);

        // Admin Üye listesi sayfası 200 OK ve demo üyelerini gösterir
        var uyeRes = await client.GetAsync("/Admin/Uye");
        Assert.Equal(HttpStatusCode.OK, uyeRes.StatusCode);
        var uyeHtml = WebUtility.HtmlDecode(await uyeRes.Content.ReadAsStringAsync());
        Assert.Contains("Zeynep Demir", uyeHtml);
        Assert.Contains("Mert Yılmaz", uyeHtml);
    }

    [Fact]
    public async Task EszamanliRandevuIstekleri_YalnizcaBiriBasariliOlur_DigeriReddedilir()
    {
        using var factory = new GuvenlikWebFactory(seedDemo: true);
        var clientA = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var clientB = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

        await GirisYapAsync(clientA, "zeynep@paticanvet.example", "1234");
        await GirisYapAsync(clientB, "mert@paticanvet.example", "1234");

        int pamukId, boncukId, muayeneId, drAyseId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            pamukId = (await db.EvcilHayvanlar.FirstAsync(h => h.Ad == "Pamuk")).Id;
            boncukId = (await db.EvcilHayvanlar.FirstAsync(h => h.Ad == "Boncuk")).Id;
            muayeneId = (await db.Hizmetler.FirstAsync(h => h.Ad == "Genel Muayene")).Id;
            drAyseId = (await db.Veterinerler.FirstAsync(v => v.AdSoyad == "Dr. Ayşe Kaya")).Id;
        }

        var gun = DateOnly.FromDateTime(DateTime.Today.AddDays(7));
        while (gun.DayOfWeek != DayOfWeek.Wednesday)
        {
            gun = gun.AddDays(1);
        }

        var saat = gun.ToDateTime(new TimeOnly(13, 0));
        var istekA = new RandevuOlusturIstegi(pamukId, muayeneId, drAyseId, saat, "Eşzamanlı A");
        var istekB = new RandevuOlusturIstegi(boncukId, muayeneId, drAyseId, saat, "Eşzamanlı B");

        var yanitlar = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/randevular", istekA),
            clientB.PostAsJsonAsync("/api/randevular", istekB));

        Assert.Single(yanitlar, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Single(yanitlar, r => r.StatusCode == HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PasifeAlinanHekim_BekleyenRandevulariReddedilir_VeGirisYapamaz_ProfilVeLockoutCalisir()
    {
        using var factory = new GuvenlikWebFactory(seedDemo: true);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

        // 1. Profilim sayfası ve bilgi güncelleme
        await GirisYapAsync(client, "zeynep@paticanvet.example", "1234");
        var profilRes = await client.GetAsync("/Profil");
        Assert.Equal(HttpStatusCode.OK, profilRes.StatusCode);
        var profilHtml = WebUtility.HtmlDecode(await profilRes.Content.ReadAsStringAsync());
        Assert.Contains("Zeynep Demir", profilHtml);

        // 2. Dr. Kerem pasife alındığında bekleyen randevusu otomatik reddedilmeli ve giriş yapamamalı
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var vetService = scope.ServiceProvider.GetRequiredService<IVeterinerService>();
            var drKerem = await db.Veterinerler.FirstAsync(v => v.AdSoyad == "Dr. Kerem Şahin");

            var pasifSonuc = await vetService.SilVeyaPasifeAlAsync(drKerem.Id);
            Assert.True(pasifSonuc.Basarili);

            var bekleyenKaldiMi = await db.Randevular
                .AnyAsync(r => r.VeterinerId == drKerem.Id && r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > DateTime.Now);
            Assert.False(bekleyenKaldiMi);
        }

        var pasifClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        var girisSayfa = await pasifClient.GetAsync("/Account/Giris");
        var tokenMatch = Regex.Match(await girisSayfa.Content.ReadAsStringAsync(), @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""");
        var pasifPost = await pasifClient.PostAsync("/Account/Giris", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Eposta"] = "kerem.sahin@paticanvet.example",
            ["Sifre"] = "1234",
            ["__RequestVerificationToken"] = tokenMatch.Groups[1].Value
        }));
        Assert.Equal(HttpStatusCode.OK, pasifPost.StatusCode);
        Assert.Contains("pasif", WebUtility.HtmlDecode(await pasifPost.Content.ReadAsStringAsync()), StringComparison.OrdinalIgnoreCase);

        // 3. 5 hatalı giriş sonrası hesap kilitlenir (lockoutOnFailure: true)
        var lockoutClient = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        string sonHtml = string.Empty;
        for (var i = 0; i < 5; i++)
        {
            var sayfa = await lockoutClient.GetAsync("/Account/Giris");
            var csrf = Regex.Match(await sayfa.Content.ReadAsStringAsync(), @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
            var deneme = await lockoutClient.PostAsync("/Account/Giris", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Eposta"] = "mert@paticanvet.example",
                ["Sifre"] = "yanlis-sifre",
                ["__RequestVerificationToken"] = csrf
            }));
            sonHtml = WebUtility.HtmlDecode(await deneme.Content.ReadAsStringAsync());
        }

        Assert.Contains("kilitlendi", sonHtml, StringComparison.OrdinalIgnoreCase);
    }
}
