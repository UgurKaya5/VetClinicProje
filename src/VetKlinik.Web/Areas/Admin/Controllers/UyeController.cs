using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde kayıtlı klinik üyelerini ve hasta/randevu özetlerini listeleyen ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UyeController : Controller
{
    private readonly IAccountService _accountService;

    public UyeController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? arama = null, CancellationToken cancellationToken = default)
    {
        var uyeler = await _accountService.AdminUyeListeleAsync(arama, cancellationToken);
        return View(new AdminUyeListeViewModel
        {
            Arama = arama,
            Uyeler = uyeler
        });
    }
}
