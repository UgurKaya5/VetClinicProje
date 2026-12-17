using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Account;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Üye kayıt, giriş, çıkış ve erişim engellendi akışlarını yöneten controller.
/// </summary>
public class AccountController : Controller
{
    private readonly IAccountService _accountService;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly UserManager<AppUser> _userManager;

    public AccountController(
        IAccountService accountService,
        SignInManager<AppUser> signInManager,
        UserManager<AppUser> userManager)
    {
        _accountService = accountService;
        _signInManager = signInManager;
        _userManager = userManager;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new KayitViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _accountService.KayitOlAsync(model);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Kayıt işlemi tamamlanamadı.");
            return View(model);
        }

        await _signInManager.SignInAsync(sonuc.Veri, isPersistent: false);
        TempData["BasariMesaji"] = "Hoş geldiniz! Üyelik kaydınız oluşturuldu.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await _userManager.FindByEmailAsync(model.Eposta.Trim());
        if (kullanici is null)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        if (await _accountService.PasifVeterinerMiAsync(kullanici.Id, HttpContext.RequestAborted))
        {
            ModelState.AddModelError(string.Empty, "Veteriner hesabınız pasif durumdadır. Klinik yöneticisi ile iletişime geçiniz.");
            return View(model);
        }

        var girisSonucu = await _signInManager.PasswordSignInAsync(
            kullanici,
            model.Sifre,
            model.BeniHatirla,
            lockoutOnFailure: true);

        if (girisSonucu.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Çok fazla hatalı giriş denemesi yaptınız. Hesabınız güvenlik nedeniyle 5 dakika geçici olarak kilitlendi.");
            return View(model);
        }

        if (!girisSonucu.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        TempData["BilgiMesaji"] = "Oturumunuz güvenli şekilde kapatıldı.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
