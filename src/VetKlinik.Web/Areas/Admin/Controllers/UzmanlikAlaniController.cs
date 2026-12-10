using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde uzmanlık alanı CRUD işlemlerini yöneten ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanlikAlaniController : Controller
{
    private readonly IUzmanlikAlaniService _uzmanlikService;

    public UzmanlikAlaniController(IUzmanlikAlaniService uzmanlikService)
    {
        _uzmanlikService = uzmanlikService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var liste = await _uzmanlikService.TumunuGetirAsync(cancellationToken);
        return View(liste);
    }

    [HttpGet]
    public IActionResult Olustur()
    {
        return View(new UzmanlikAlaniFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _uzmanlikService.OlusturAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Uzmanlık alanı eklenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" uzmanlık alanı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken)
    {
        var kayit = await _uzmanlikService.GetirAsync(id, cancellationToken);
        if (kayit is null)
        {
            return NotFound();
        }

        return View(new UzmanlikAlaniFormViewModel { Id = kayit.Id, Ad = kayit.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(UzmanlikAlaniFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _uzmanlikService.GuncelleAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Uzmanlık alanı güncellenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken)
    {
        var kayit = await _uzmanlikService.GetirAsync(id, cancellationToken);
        if (kayit is null)
        {
            return NotFound();
        }

        return View(kayit);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken)
    {
        var sonuc = await _uzmanlikService.SilAsync(id, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Uzmanlık alanı silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
