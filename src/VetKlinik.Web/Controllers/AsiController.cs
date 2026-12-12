using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Admin ve yetkili Veteriner hekimlerin aşı kaydı eklemesi, güncellemesi ve silmesi için ince controller.
/// </summary>
[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class AsiController : Controller
{
    private readonly IAsiService _asiService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly ICurrentUserService _currentUser;

    public AsiController(
        IAsiService asiService,
        IEvcilHayvanService hayvanService,
        ICurrentUserService currentUser)
    {
        _asiService = asiService;
        _hayvanService = hayvanService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Ekle(int hayvanId, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = _currentUser.VeterinerMi ? await _currentUser.VeterinerIdGetirAsync(cancellationToken) : null;

        var detay = await _hayvanService.DetayGetirAsync(hayvanId, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken);
        if (detay is null || !detay.AsiDuzenleyebilirMi)
        {
            return NotFound();
        }

        return View(new AsiFormViewModel
        {
            EvcilHayvanId = detay.Id,
            HayvanAdi = detay.Ad,
            ReturnUrl = returnUrl
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = _currentUser.VeterinerMi ? await _currentUser.VeterinerIdGetirAsync(cancellationToken) : null;

        var sonuc = await _asiService.EkleAsync(model, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Aşı kaydı eklenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.AsiAdi.Trim()}\" aşı kaydı eklendi.";
        return Yonlendir(model.EvcilHayvanId, model.ReturnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = _currentUser.VeterinerMi ? await _currentUser.VeterinerIdGetirAsync(cancellationToken) : null;

        var form = await _asiService.GetirAsync(id, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken);
        if (form is null)
        {
            return NotFound();
        }

        form.ReturnUrl = returnUrl;
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(AsiFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = _currentUser.VeterinerMi ? await _currentUser.VeterinerIdGetirAsync(cancellationToken) : null;

        var sonuc = await _asiService.GuncelleAsync(model, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Aşı kaydı güncellenemedi.");
            return View(model);
        }

        TempData["BasariMesaji"] = "Aşı kaydı güncellendi.";
        return Yonlendir(model.EvcilHayvanId, model.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = _currentUser.VeterinerMi ? await _currentUser.VeterinerIdGetirAsync(cancellationToken) : null;

        var mevcut = await _asiService.GetirAsync(id, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken);
        if (mevcut is null)
        {
            return NotFound();
        }

        var sonuc = await _asiService.SilAsync(id, kullaniciId, _currentUser.AdminMi, veterinerId, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Aşı kaydı silinemedi.";
        }
        else
        {
            TempData["BasariMesaji"] = "Aşı kaydı silindi.";
        }

        return Yonlendir(mevcut.EvcilHayvanId, returnUrl);
    }

    private IActionResult Yonlendir(int hayvanId, string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            var ayirici = returnUrl.Contains('?') ? "&" : "?";
            var hedef = returnUrl.Contains("sekme=", StringComparison.OrdinalIgnoreCase)
                ? returnUrl
                : $"{returnUrl}{ayirici}sekme=asilar";
            return LocalRedirect(hedef);
        }

        if (_currentUser.AdminMi)
        {
            return RedirectToAction("Detay", "EvcilHayvan", new { area = "Admin", id = hayvanId, sekme = "asilar" });
        }

        return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId, sekme = "asilar" });
    }
}
