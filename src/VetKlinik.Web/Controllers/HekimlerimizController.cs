using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Herkese açık "Hekimlerimiz" sayfasını sunan controller.
/// </summary>
[AllowAnonymous]
public class HekimlerimizController : Controller
{
    private readonly IVeterinerService _veterinerService;

    public HekimlerimizController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var hekimler = await _veterinerService.AktifHekimleriGetirAsync(cancellationToken);
        return View(hekimler);
    }
}
