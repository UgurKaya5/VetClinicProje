using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VetKlinik.Web.Controllers;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Tests;

public class HomeControllerTests
{
    [Fact]
    public async Task Index_GercekVerilerleViewResultDoner()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseSqlite(connection));
        services.AddIdentityCore<AppUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();
        services.AddScoped<ICalismaSaatiService, CalismaSaatiService>();
        services.AddScoped<IVeterinerService, VeterinerService>();

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db);

        var veterinerService = scope.ServiceProvider.GetRequiredService<IVeterinerService>();
        var controller = new HomeController(veterinerService);

        var sonuc = await controller.Index(CancellationToken.None);

        var viewResult = Assert.IsType<ViewResult>(sonuc);
        var model = Assert.IsType<AnaSayfaViewModel>(viewResult.Model);
        Assert.Equal(6, model.Hizmetler.Count);
        Assert.Equal(7, model.KlinikSaatleri.Count);
    }
}
