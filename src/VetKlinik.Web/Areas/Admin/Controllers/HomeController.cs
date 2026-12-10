using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin ana pano controller'ı.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HomeController : Controller
{
    private readonly IAdminPanoService _panoService;

    public HomeController(IAdminPanoService panoService)
    {
        _panoService = panoService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _panoService.PanoGetirAsync(cancellationToken: cancellationToken);
        return View(model);
    }
}
