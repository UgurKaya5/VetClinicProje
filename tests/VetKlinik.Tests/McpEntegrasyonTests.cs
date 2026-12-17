using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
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
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class McpEntegrasyonTests
{
    private sealed class McpWebFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection _connection;

        public McpWebFactory()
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

    private sealed record McpTestVerisi(
        string UyeAId,
        string TokenA,
        int TokenAId,
        int VetId,
        int MuayeneHizmetId);

    private static async Task<McpTestVerisi> VeriyiHazirlaAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var tokenService = scope.ServiceProvider.GetRequiredService<IMcpTokenService>();

        var uyeA = new AppUser { UserName = "mcp.a@patican.test", Email = "mcp.a@patican.test", AdSoyad = "MCP Üye A", EmailConfirmed = true };
        var uyeB = new AppUser { UserName = "mcp.b@patican.test", Email = "mcp.b@patican.test", AdSoyad = "MCP Üye B", EmailConfirmed = true };
        await userManager.CreateAsync(uyeA, "1234");
        await userManager.AddToRoleAsync(uyeA, Roller.Uye);
        await userManager.CreateAsync(uyeB, "1234");
        await userManager.AddToRoleAsync(uyeB, Roller.Uye);

        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Genel Muayene");
        var vet = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Kaya",
            Unvan = "Uzman Veteriner Hekim",
            Aktif = true,
            Hizmetler = [muayene],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var pamuk = new EvcilHayvan
        {
            SahipId = uyeA.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 5, 1),
            Kilo = 4.2m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-6)),
                    SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(14))
                }
            ]
        };

        var karabas = new EvcilHayvan
        {
            SahipId = uyeB.Id,
            Ad = "Karabaş",
            Tur = "Köpek",
            Irk = "Golden",
            DogumTarihi = new DateOnly(2022, 3, 1),
            Kilo = 23m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = DateOnly.FromDateTime(DateTime.Today.AddMonths(-5)),
                    SonrakiDozTarihi = DateOnly.FromDateTime(DateTime.Today.AddDays(20))
                }
            ]
        };

        db.Veterinerler.Add(vet);
        db.EvcilHayvanlar.AddRange(pamuk, karabas);
        await db.SaveChangesAsync();

        var tokenSonuc = await tokenService.OlusturAsync(uyeA.Id, "Test İstemcisi");
        Assert.True(tokenSonuc.Basarili);
        Assert.NotNull(tokenSonuc.Veri);

        // Veritabanında düz anahtar değil yalnızca SHA-256 hash tutulmalı
        var dbKayit = await db.McpErisimAnahtarlari.FirstAsync(m => m.Id == tokenSonuc.Veri!.Id);
        Assert.NotEqual(tokenSonuc.Veri.DuzAnahtar, dbKayit.TokenHash);
        Assert.Equal(McpTokenService.HashHesapla(tokenSonuc.Veri.DuzAnahtar), dbKayit.TokenHash);

        return new McpTestVerisi(uyeA.Id, tokenSonuc.Veri.DuzAnahtar, tokenSonuc.Veri.Id, vet.Id, muayene.Id);
    }

    private static async Task<HttpResponseMessage> McpIstekGonderAsync(HttpClient client, string? bearerToken, object jsonRpcGovde)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/mcp");
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        req.Content = new StringContent(JsonSerializer.Serialize(jsonRpcGovde), Encoding.UTF8, "application/json");
        return await client.SendAsync(req);
    }

    private static async Task<JsonDocument> McpJsonOkuAsync(HttpResponseMessage response)
    {
        var govde = await response.Content.ReadAsStringAsync();
        if (response.Content.Headers.ContentType?.MediaType == "text/event-stream")
        {
            var dataSatiri = govde
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .FirstOrDefault(s => s.StartsWith("data:", StringComparison.OrdinalIgnoreCase));
            Assert.False(string.IsNullOrWhiteSpace(dataSatiri), $"SSE içinde data satırı bulunamadı: {govde}");
            var jsonParca = dataSatiri!["data:".Length..].Trim();
            return JsonDocument.Parse(jsonParca);
        }

        return JsonDocument.Parse(govde);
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

    [Fact]
    public async Task McpUcNoktasi_TokensizVeyaGecersizTokenIle401Doner()
    {
        using var factory = new McpWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var initGovde = new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-03-26",
                capabilities = new { },
                clientInfo = new { name = "test", version = "1.0" }
            }
        };

        var tokensiz = await McpIstekGonderAsync(client, null, initGovde);
        Assert.Equal(HttpStatusCode.Unauthorized, tokensiz.StatusCode);

        var gecersiz = await McpIstekGonderAsync(client, "ptc_gecersiz_anahtar", initGovde);
        Assert.Equal(HttpStatusCode.Unauthorized, gecersiz.StatusCode);
    }

    [Fact]
    public async Task McpAraclari_6AracListelenir_KullaniciVerisiIzoleEdilir_VeIptalSonrasi401Doner()
    {
        using var factory = new McpWebFactory();
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var veri = await VeriyiHazirlaAsync(factory);

        // 1. initialize
        var initRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 1,
            method = "initialize",
            @params = new
            {
                protocolVersion = "2025-03-26",
                capabilities = new { },
                clientInfo = new { name = "test", version = "1.0" }
            }
        });
        Assert.Equal(HttpStatusCode.OK, initRes.StatusCode);

        // 2. tools/list — 6 aracın tamamı kayıtlı olmalı
        var listRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 2,
            method = "tools/list",
            @params = new { }
        });
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        using var listDoc = await McpJsonOkuAsync(listRes);
        var aracAdlari = listDoc.RootElement
            .GetProperty("result")
            .GetProperty("tools")
            .EnumerateArray()
            .Select(t => t.GetProperty("name").GetString()!)
            .ToHashSet();

        Assert.Contains("hayvanlarim", aracAdlari);
        Assert.Contains("hizmetler", aracAdlari);
        Assert.Contains("uygun_saatler", aracAdlari);
        Assert.Contains("asi_takvimi", aracAdlari);
        Assert.Contains("randevularim", aracAdlari);
        Assert.Contains("randevu_olustur", aracAdlari);

        // 3. hayvanlarim — yalnızca A'nın hayvanı (Pamuk) dönmeli, B'nin (Karabaş) dönmemeli
        var hayvanRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 3,
            method = "tools/call",
            @params = new { name = "hayvanlarim", arguments = new { } }
        });
        Assert.Equal(HttpStatusCode.OK, hayvanRes.StatusCode);
        var hayvanMetin = (await McpJsonOkuAsync(hayvanRes)).RootElement.ToString();
        Assert.Contains("Pamuk", hayvanMetin);
        Assert.DoesNotContain("Karabaş", hayvanMetin);

        // 4. asi_takvimi — kendi hayvanı başarılı, başkasının hayvanı "bulunamadı"
        var kendiAsiRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 4,
            method = "tools/call",
            @params = new { name = "asi_takvimi", arguments = new { hayvanAdi = "pamuk" } }
        });
        var kendiAsiMetin = (await McpJsonOkuAsync(kendiAsiRes)).RootElement.ToString();
        Assert.Contains("Kuduz", kendiAsiMetin);

        var baskasiAsiRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 5,
            method = "tools/call",
            @params = new { name = "asi_takvimi", arguments = new { hayvanAdi = "Karabaş" } }
        });
        var baskasiAsiMetin = (await McpJsonOkuAsync(baskasiAsiRes)).RootElement.ToString();
        Assert.Contains("bulunamad", baskasiAsiMetin, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Karma", baskasiAsiMetin);

        // 5. uygun_saatler + randevu_olustur + çakışma önerisi + randevularim
        var pazartesi = GelecekPazartesiBul();
        var uygunRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 6,
            method = "tools/call",
            @params = new { name = "uygun_saatler", arguments = new { hizmetId = veri.MuayeneHizmetId, tarih = pazartesi.ToString("yyyy-MM-dd") } }
        });
        var uygunMetin = (await McpJsonOkuAsync(uygunRes)).RootElement.ToString();
        Assert.Contains("10:00", uygunMetin);

        var randevuOlusturRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 7,
            method = "tools/call",
            @params = new
            {
                name = "randevu_olustur",
                arguments = new
                {
                    hayvanAdi = "Pamuk",
                    hizmetId = veri.MuayeneHizmetId,
                    veterinerId = veri.VetId,
                    tarihSaat = $"{pazartesi:yyyy-MM-dd} 10:00",
                    notlar = "MCP ile alındı"
                }
            }
        });
        var olusturMetin = (await McpJsonOkuAsync(randevuOlusturRes)).RootElement.ToString();
        Assert.Contains("Bekliyor", olusturMetin);

        // Aynı saate ikinci istek: çakışma + en yakın boş saat (10:30)
        var cakisanRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 8,
            method = "tools/call",
            @params = new
            {
                name = "randevu_olustur",
                arguments = new
                {
                    hayvanAdi = "Pamuk",
                    hizmetId = veri.MuayeneHizmetId,
                    veterinerId = veri.VetId,
                    tarihSaat = $"{pazartesi:yyyy-MM-dd} 10:00"
                }
            }
        });
        var cakisanMetin = (await McpJsonOkuAsync(cakisanRes)).RootElement.ToString();
        Assert.Contains("10:30", cakisanMetin);

        var randevularimRes = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 9,
            method = "tools/call",
            @params = new { name = "randevularim", arguments = new { } }
        });
        var randevularimMetin = (await McpJsonOkuAsync(randevularimRes)).RootElement.ToString();
        Assert.Contains("Pamuk", randevularimMetin);

        // 6. Anahtar iptal edildikten sonra 401 dönmeli
        using (var scope = factory.Services.CreateScope())
        {
            var tokenService = scope.ServiceProvider.GetRequiredService<IMcpTokenService>();
            var iptal = await tokenService.IptalEtAsync(veri.TokenAId, veri.UyeAId);
            Assert.True(iptal.Basarili);
        }

        var iptalSonrasi = await McpIstekGonderAsync(client, veri.TokenA, new
        {
            jsonrpc = "2.0",
            id = 10,
            method = "tools/list",
            @params = new { }
        });
        Assert.Equal(HttpStatusCode.Unauthorized, iptalSonrasi.StatusCode);
    }
}
