using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly IVeterinerService _veterinerService;

    public HomeController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _veterinerService.AnaSayfaVerisiGetirAsync(cancellationToken);
        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult DurumKodu(int kod = 404)
    {
        Response.StatusCode = kod;
        if (kod == StatusCodes.Status404NotFound)
        {
            return View("Bulunamadi");
        }

        return View("Error", new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
