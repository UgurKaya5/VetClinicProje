using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde hizmet bazlı randevu ve ciro raporunu görselleştiren ince controller.
/// Hesaplamalar IRaporService üzerinden REST API ile aynı iş mantığını kullanır.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RaporController : Controller
{
    private readonly IRaporService _raporService;

    public RaporController(IRaporService raporService)
    {
        _raporService = raporService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        DateOnly? baslangic = null,
        DateOnly? bitis = null,
        CancellationToken cancellationToken = default)
    {
        var sonuc = await _raporService.HizmetRaporuGetirAsync(baslangic, bitis, cancellationToken);
        if (!sonuc.Basarili || sonuc.Veri is null)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Rapor oluşturulamadı.";
            var varsayilan = await _raporService.HizmetRaporuGetirAsync(null, null, cancellationToken);
            return View(varsayilan.Veri!);
        }

        return View(sonuc.Veri);
    }
}
