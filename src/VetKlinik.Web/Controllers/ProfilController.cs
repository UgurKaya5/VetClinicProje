using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Oturumdaki kullanıcının kişisel MCP erişim anahtarlarını yönettiği profil controller'ı.
/// </summary>
[Authorize]
public class ProfilController : Controller
{
    private readonly IMcpTokenService _mcpTokenService;
    private readonly ICurrentUserService _currentUser;

    public ProfilController(IMcpTokenService mcpTokenService, ICurrentUserService currentUser)
    {
        _mcpTokenService = mcpTokenService;
        _currentUser = currentUser;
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
