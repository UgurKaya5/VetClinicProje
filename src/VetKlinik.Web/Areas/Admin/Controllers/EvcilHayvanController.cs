using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde tüm evcil hayvanları sahipleriyle birlikte listeleyen ve düzenleyen ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class EvcilHayvanController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;
    private readonly ICurrentUserService _currentUser;

    public EvcilHayvanController(IEvcilHayvanService hayvanService, ICurrentUserService currentUser)
    {
        _hayvanService = hayvanService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var liste = await _hayvanService.TumHayvanlariGetirAsync(cancellationToken);
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var detay = await _hayvanService.DetayGetirAsync(id, kullaniciId, adminMi: true, cancellationToken: cancellationToken);
        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var form = await _hayvanService.FormGetirAsync(id, kullaniciId, adminMi: true, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(EvcilHayvanFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var sonuc = await _hayvanService.GuncelleAsync(model, kullaniciId, adminMi: true, cancellationToken);
        if (!sonuc.Basarili)
        {
            if (sonuc.Hata == "Evcil hayvan bulunamadı.")
            {
                return NotFound();
            }

            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Evcil hayvan güncellenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var form = await _hayvanService.FormGetirAsync(id, kullaniciId, adminMi: true, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var sonuc = await _hayvanService.SilAsync(id, kullaniciId, adminMi: true, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Evcil hayvan silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
