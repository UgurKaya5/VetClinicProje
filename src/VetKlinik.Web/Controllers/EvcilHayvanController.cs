using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Üyelerin kendi evcil hayvanlarını yönettiği ("Hayvanlarım") ince controller.
/// Tüm sahiplik ve dosya doğrulama kuralları EvcilHayvanService içindedir.
/// </summary>
[Authorize]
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
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var liste = await _hayvanService.KullanicininHayvanlariniGetirAsync(kullaniciId, cancellationToken);
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var veterinerId = _currentUser.VeterinerMi
            ? await _currentUser.VeterinerIdGetirAsync(cancellationToken)
            : null;

        var detay = await _hayvanService.DetayGetirAsync(
            id,
            kullaniciId,
            adminMi: _currentUser.AdminMi,
            veterinerId: veterinerId,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    [HttpGet]
    public async Task<IActionResult> AsiKarnesi(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var veterinerId = _currentUser.VeterinerMi
            ? await _currentUser.VeterinerIdGetirAsync(cancellationToken)
            : null;

        var detay = await _hayvanService.DetayGetirAsync(
            id,
            kullaniciId,
            adminMi: _currentUser.AdminMi,
            veterinerId: veterinerId,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Olustur()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvanFormViewModel model, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hayvanService.OlusturAsync(model, kullaniciId, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Evcil hayvan eklenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.Ad.Trim()}\" başarıyla kaydedildi.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri });
    }

    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var form = await _hayvanService.FormGetirAsync(id, kullaniciId, adminMi: false, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        return View(form);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(EvcilHayvanFormViewModel model, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _hayvanService.GuncelleAsync(model, kullaniciId, adminMi: false, cancellationToken);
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
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var form = await _hayvanService.FormGetirAsync(id, kullaniciId, adminMi: false, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        return View(form);
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var sonuc = await _hayvanService.SilAsync(id, kullaniciId, adminMi: false, cancellationToken);
        if (!sonuc.Basarili)
        {
            if (sonuc.Hata == "Evcil hayvan bulunamadı.")
            {
                return NotFound();
            }

            TempData["HataMesaji"] = sonuc.Hata ?? "Evcil hayvan silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
