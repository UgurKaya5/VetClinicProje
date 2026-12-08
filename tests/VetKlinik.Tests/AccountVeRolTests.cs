using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Account;

namespace VetKlinik.Tests;

public class AccountVeRolTests
{
    private static async Task<(SqliteConnection Connection, ServiceProvider Provider)> IdentityOrtamiOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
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

        services.AddScoped<IAccountService, AccountService>();

        var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await SeedData.SeedIdentityAsync(roleManager, userManager);

        return (connection, provider);
    }

    [Fact]
    public async Task KayitOlanKullanici_UyeRoluAlir()
    {
        var (connection, provider) = await IdentityOrtamiOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var accountService = scope.ServiceProvider.GetRequiredService<IAccountService>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var sonuc = await accountService.KayitOlAsync(new KayitViewModel
            {
                AdSoyad = "Zeynep Kaya",
                Telefon = "0555 111 22 33",
                Eposta = "zeynep@example.com",
                Sifre = "1234",
                SifreTekrar = "1234"
            });

            Assert.True(sonuc.Basarili);
            Assert.NotNull(sonuc.Veri);
            Assert.Equal("Zeynep Kaya", sonuc.Veri!.AdSoyad);
            Assert.True(await userManager.IsInRoleAsync(sonuc.Veri, Roller.Uye));
            Assert.False(await userManager.IsInRoleAsync(sonuc.Veri, Roller.Admin));
            Assert.False(await userManager.IsInRoleAsync(sonuc.Veri, Roller.Veteriner));
        }
    }

    [Fact]
    public async Task AyniEpostaIleIkinciKayit_Reddedilir()
    {
        var (connection, provider) = await IdentityOrtamiOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var accountService = scope.ServiceProvider.GetRequiredService<IAccountService>();

            var ilk = await accountService.KayitOlAsync(new KayitViewModel
            {
                AdSoyad = "Ali Veli",
                Telefon = "0555 000 00 01",
                Eposta = "ali@example.com",
                Sifre = "123",
                SifreTekrar = "123"
            });

            var ikinci = await accountService.KayitOlAsync(new KayitViewModel
            {
                AdSoyad = "Ali Veli 2",
                Telefon = "0555 000 00 02",
                Eposta = "ali@example.com",
                Sifre = "456",
                SifreTekrar = "456"
            });

            Assert.True(ilk.Basarili);
            Assert.False(ikinci.Basarili);
            Assert.NotNull(ikinci.Hata);
        }
    }

    [Fact]
    public async Task SeedIdentity_UcRoluVeAdminKullanicisiniOlusturur()
    {
        var (connection, provider) = await IdentityOrtamiOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            // İdempotent olduğunu teyit etmek için tekrar çağır
            await SeedData.SeedIdentityAsync(roleManager, userManager);

            Assert.True(await roleManager.RoleExistsAsync(Roller.Admin));
            Assert.True(await roleManager.RoleExistsAsync(Roller.Veteriner));
            Assert.True(await roleManager.RoleExistsAsync(Roller.Uye));

            var admin = await userManager.FindByEmailAsync(SeedData.VarsayilanAdminEposta);
            Assert.NotNull(admin);
            Assert.True(await userManager.IsInRoleAsync(admin!, Roller.Admin));
            Assert.True(await userManager.CheckPasswordAsync(admin!, SeedData.VarsayilanAdminSifre));
        }
    }

    [Fact]
    public async Task CurrentUserService_KullaniciVeVeterinerIdOkur()
    {
        var (connection, provider) = await IdentityOrtamiOlusturAsync();
        await using (connection)
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var vetUser = new AppUser
            {
                UserName = "hekim@patican.test",
                Email = "hekim@patican.test",
                AdSoyad = "Dr. Mert Demir"
            };
            await userManager.CreateAsync(vetUser, "vet123");
            await userManager.AddToRoleAsync(vetUser, Roller.Veteriner);

            var hekim = new Veteriner
            {
                AdSoyad = "Dr. Mert Demir",
                Unvan = "Veteriner Hekim",
                KullaniciId = vetUser.Id,
                Aktif = true
            };
            db.Veterinerler.Add(hekim);
            await db.SaveChangesAsync();

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, vetUser.Id),
                new Claim(ClaimTypes.Email, vetUser.Email!),
                new Claim(ClaimTypes.Role, Roller.Veteriner)
            };
            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            };
            var accessor = new HttpContextAccessor { HttpContext = httpContext };

            var currentUser = new CurrentUserService(accessor, db);

            Assert.True(currentUser.GirisYaptiMi);
            Assert.Equal(vetUser.Id, currentUser.KullaniciId);
            Assert.True(currentUser.VeterinerMi);
            Assert.False(currentUser.AdminMi);
            Assert.Equal(hekim.Id, await currentUser.VeterinerIdGetirAsync());
        }
    }
}
