using System.Net;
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
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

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

        // Mert'in hayvanı ve randevusu üzerinde tam IDOR koruması (404)
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/Detay/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/AsiKarnesi/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/Duzenle/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/EvcilHayvan/Sil/{mertHayvanId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Randevu/Detay/{mertRandevuId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/hayvanlar/{mertHayvanId}/asilar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/randevular/{mertRandevuId}")).StatusCode);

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
    }
}
