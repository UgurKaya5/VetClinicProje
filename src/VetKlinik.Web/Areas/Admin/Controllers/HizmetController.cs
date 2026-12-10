using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde hizmet CRUD işlemlerini yöneten ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetController : Controller
{
    private readonly IHizmetService _hizmetService;

    public HizmetController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var liste = await _hizmetService.TumunuGetirAsync(cancellationToken);
        return View(liste);
    }

    [HttpGet]
    public IActionResult Olustur()
    {
        return View(new HizmetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(HizmetFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hizmetService.OlusturAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Hizmet oluşturulamadı.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" hizmeti başarıyla eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken)
    {
        var hizmet = await _hizmetService.GetirAsync(id, cancellationToken);
        if (hizmet is null)
        {
            return NotFound();
        }

        var model = new HizmetFormViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Aktif = hizmet.Aktif
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(HizmetFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hizmetService.GuncelleAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Hizmet güncellenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken)
    {
        var hizmet = await _hizmetService.GetirAsync(id, cancellationToken);
        if (hizmet is null)
        {
            return NotFound();
        }

        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken)
    {
        var sonuc = await _hizmetService.SilVeyaPasifeAlAsync(id, cancellationToken);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "İşlem tamamlanamadı.";
            return RedirectToAction(nameof(Index));
        }

        if (sonuc.Veri.PasifeAlindi)
        {
            TempData["BilgiMesaji"] = sonuc.Veri.Mesaj;
        }
        else
        {
            TempData["BasariMesaji"] = sonuc.Veri.Mesaj;
        }

        return RedirectToAction(nameof(Index));
    }
}
