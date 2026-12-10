using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Klinik çalışma saatlerini 7 satırlık tek formda yöneten ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class CalismaSaatiController : Controller
{
    private readonly ICalismaSaatiService _calismaSaatiService;

    public CalismaSaatiController(ICalismaSaatiService calismaSaatiService)
    {
        _calismaSaatiService = calismaSaatiService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = await _calismaSaatiService.TumunuGetirAsync(cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CalismaSaatleriFormViewModel model, CancellationToken cancellationToken)
    {
        foreach (var satir in model.Gunler)
        {
            satir.GunAdi = CalismaSaatiService.GunTurkceAdi(satir.Gun);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _calismaSaatiService.TopluGuncelleAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Çalışma saatleri kaydedilemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = "Klinik çalışma saatleri başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
