using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Oturumdaki kullanıcının profil bilgilerini, şifresini ve kişisel MCP erişim anahtarlarını yönettiği controller.
/// </summary>
[Authorize]
public class ProfilController : Controller
{
    private readonly IAccountService _accountService;
    private readonly IMcpTokenService _mcpTokenService;
    private readonly ICurrentUserService _currentUser;

    public ProfilController(
        IAccountService accountService,
        IMcpTokenService mcpTokenService,
        ICurrentUserService currentUser)
    {
        _accountService = accountService;
        _mcpTokenService = mcpTokenService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var bilgi = await _accountService.ProfilBilgisiGetirAsync(kullaniciId, cancellationToken);
        if (bilgi is null)
        {
            return NotFound();
        }

        return View(new ProfilSayfaViewModel
        {
            BilgiForm = bilgi,
            SifreForm = new SifreDegistirFormViewModel(),
            RolEtiketi = AktifRolEtiketi()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BilgileriGuncelle(
        [Bind(Prefix = "BilgiForm")] ProfilBilgiFormViewModel form,
        CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var mevcut = await _accountService.ProfilBilgisiGetirAsync(kullaniciId, cancellationToken);
        if (mevcut is null)
        {
            return NotFound();
        }

        form.Eposta = mevcut.Eposta;

        if (!ModelState.IsValid)
        {
            return View("Index", new ProfilSayfaViewModel
            {
                BilgiForm = form,
                SifreForm = new SifreDegistirFormViewModel(),
                RolEtiketi = AktifRolEtiketi()
            });
        }

        var sonuc = await _accountService.ProfilGuncelleAsync(kullaniciId, form, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Profil bilgileri güncellenemedi.");
            return View("Index", new ProfilSayfaViewModel
            {
                BilgiForm = form,
                SifreForm = new SifreDegistirFormViewModel(),
                RolEtiketi = AktifRolEtiketi()
            });
        }

        TempData["BasariMesaji"] = "Profil bilgileriniz güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SifreDegistir(
        [Bind(Prefix = "SifreForm")] SifreDegistirFormViewModel form,
        CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var mevcut = await _accountService.ProfilBilgisiGetirAsync(kullaniciId, cancellationToken);
        if (mevcut is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View("Index", new ProfilSayfaViewModel
            {
                BilgiForm = mevcut,
                SifreForm = form,
                RolEtiketi = AktifRolEtiketi()
            });
        }

        var sonuc = await _accountService.SifreDegistirAsync(kullaniciId, form);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError("SifreForm.MevcutSifre", sonuc.Hata ?? "Şifre değiştirilemedi.");
            return View("Index", new ProfilSayfaViewModel
            {
                BilgiForm = mevcut,
                SifreForm = form,
                RolEtiketi = AktifRolEtiketi()
            });
        }

        TempData["BasariMesaji"] = "Şifreniz başarıyla güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> McpErisimi(CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var model = await SayfaModeliHazirlaAsync(kullaniciId, new McpAnahtarOlusturViewModel(), cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarOlustur(
        [Bind(Prefix = "Form")] McpAnahtarOlusturViewModel form,
        CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            var model = await SayfaModeliHazirlaAsync(kullaniciId, form, cancellationToken);
            return View("McpErisimi", model);
        }

        var sonuc = await _mcpTokenService.OlusturAsync(kullaniciId, form.Ad, form.GecerlilikGun, cancellationToken);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            ModelState.AddModelError("Form.Ad", sonuc.Hata ?? "Erişim anahtarı oluşturulamadı.");
            var model = await SayfaModeliHazirlaAsync(kullaniciId, form, cancellationToken);
            return View("McpErisimi", model);
        }

        TempData["YeniMcpAnahtari"] = sonuc.Veri.DuzAnahtar;
        TempData["YeniMcpAnahtarAdi"] = sonuc.Veri.Ad;
        TempData["BasariMesaji"] = $"\"{sonuc.Veri.Ad}\" anahtarı oluşturuldu. Düz anahtarı şimdi kopyalayın; güvenlik gereği tekrar gösterilmeyecektir.";
        return RedirectToAction(nameof(McpErisimi));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnahtarIptalEt(int id, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var sonuc = await _mcpTokenService.IptalEtAsync(id, kullaniciId, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Anahtar iptal edilemedi.";
        }
        else
        {
            TempData["BasariMesaji"] = "MCP erişim anahtarı iptal edildi.";
        }

        return RedirectToAction(nameof(McpErisimi));
    }

    private string AktifRolEtiketi() =>
        _currentUser.AdminMi ? "Admin"
        : _currentUser.VeterinerMi ? "Veteriner"
        : "Üye";

    private async Task<McpErisimiSayfaViewModel> SayfaModeliHazirlaAsync(
        string kullaniciId,
        McpAnahtarOlusturViewModel form,
        CancellationToken cancellationToken)
    {
        var anahtarlar = await _mcpTokenService.ListeleAsync(kullaniciId, cancellationToken);
        var tabanAdres = $"{Request.Scheme}://{Request.Host}";

        return new McpErisimiSayfaViewModel
        {
            Form = form,
            Anahtarlar = anahtarlar,
            YeniOlusturulanAnahtar = TempData["YeniMcpAnahtari"] as string,
            YeniOlusturulanAd = TempData["YeniMcpAnahtarAdi"] as string,
            McpUcNoktaAdresi = $"{tabanAdres}/mcp"
        };
    }
}
