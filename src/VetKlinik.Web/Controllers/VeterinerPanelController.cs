using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Veteriner hekimlerin yalnızca kendi randevularını yönettiği (onay, ret, muayene notuyla tamamlama) ince controller.
/// Tüm iş ve yetki kuralları RandevuService içindedir.
/// </summary>
[Authorize(Roles = Roller.Veteriner)]
public class VeterinerPanelController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly ICurrentUserService _currentUser;

    public VeterinerPanelController(IRandevuService randevuService, ICurrentUserService currentUser)
    {
        _randevuService = randevuService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Oturumdaki veteriner hekimin kendi randevularını Bugün, Yaklaşan, Onay Bekleyen ve Geçmiş sekmeleriyle listeler.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(string? sekme = null, CancellationToken cancellationToken = default)
    {
        var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
        if (!veterinerId.HasValue)
        {
            return View(new VeterinerPanelViewModel { ProfilBagliMi = false });
        }

        var tumRandevular = await _randevuService.VeterinerinRandevulariAsync(veterinerId.Value, cancellationToken);
        var bugun = DateTime.Today;

        var gecerliSekme = sekme is "bugun" or "yaklasan" or "bekleyen" or "gecmis"
            ? sekme
            : "bugun";

        var model = new VeterinerPanelViewModel
        {
            ProfilBagliMi = true,
            AktifSekme = gecerliSekme,
            Bugun = tumRandevular
                .Where(r => r.Baslangic.Date == bugun)
                .OrderBy(r => r.Baslangic)
                .ToList(),
            Yaklasan = tumRandevular
                .Where(r => r.Baslangic.Date > bugun
                            && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
                .OrderBy(r => r.Baslangic)
                .ToList(),
            Bekleyenler = tumRandevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.Baslangic)
                .ToList(),
            Gecmis = tumRandevular
                .Where(r => r.Baslangic.Date < bugun
                            || r.Durum == RandevuDurumu.Tamamlandi
                            || r.Durum == RandevuDurumu.Reddedildi
                            || r.Durum == RandevuDurumu.IptalEdildi)
                .OrderByDescending(r => r.Baslangic)
                .ToList()
        };

        return View(model);
    }

    /// <summary>
    /// Hekimin kendisine ait onay bekleyen bir randevuyu onaylar.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? sekme = null, CancellationToken cancellationToken = default)
    {
        var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
        if (!veterinerId.HasValue)
        {
            TempData["HataMesaji"] = "Hesabınıza bağlı veteriner profili bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var sonuc = await _randevuService.OnaylaAsync(id, adminMi: false, veterinerId: veterinerId.Value, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu onaylanamadı.";
        }
        else
        {
            TempData["BasariMesaji"] = $"{sonuc.Veri!.HayvanAdi} için {sonuc.Veri.Baslangic:dd.MM.yyyy HH:mm} randevusu onaylandı.";
        }

        return RedirectToAction(nameof(Index), new { sekme });
    }

    /// <summary>
    /// Hekimin kendisine ait onay bekleyen bir randevuyu ret nedeni belirterek reddeder.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string redNedeni, string? sekme = null, CancellationToken cancellationToken = default)
    {
        var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
        if (!veterinerId.HasValue)
        {
            TempData["HataMesaji"] = "Hesabınıza bağlı veteriner profili bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var sonuc = await _randevuService.ReddetAsync(id, redNedeni, adminMi: false, veterinerId: veterinerId.Value, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu reddedilemedi.";
        }
        else
        {
            TempData["BilgiMesaji"] = $"{sonuc.Veri!.HayvanAdi} için randevu reddedildi.";
        }

        return RedirectToAction(nameof(Index), new { sekme });
    }

    /// <summary>
    /// Başlangıç saati geçmiş onaylı bir randevu için muayene notu ve tamamlama formunu açar.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Tamamla(int id, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
        if (!veterinerId.HasValue)
        {
            return NotFound();
        }

        var detay = await _randevuService.DetayGetirAsync(
            id,
            kullaniciId,
            adminMi: false,
            veterinerId: veterinerId.Value,
            cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        if (detay.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["HataMesaji"] = "Yalnızca onaylanmış randevular tamamlanabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (detay.Baslangic > DateTime.Now)
        {
            TempData["HataMesaji"] = "Başlangıç saati henüz gelmemiş bir randevu tamamlanamaz.";
            return RedirectToAction(nameof(Index));
        }

        return View(new MuayeneNotuFormViewModel
        {
            RandevuId = detay.Id,
            RandevuBilgisi = detay
        });
    }

    /// <summary>
    /// Onaylı randevuyu tanı, tedavi ve klinik notuyla tamamlar.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(MuayeneNotuFormViewModel model, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId ?? string.Empty;
        var veterinerId = await _currentUser.VeterinerIdGetirAsync(cancellationToken);
        if (!veterinerId.HasValue)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.RandevuBilgisi = await _randevuService.DetayGetirAsync(
                model.RandevuId,
                kullaniciId,
                adminMi: false,
                veterinerId: veterinerId.Value,
                cancellationToken);
            if (model.RandevuBilgisi is null)
            {
                return NotFound();
            }

            return View(model);
        }

        var sonuc = await _randevuService.TamamlaAsync(
            model.RandevuId,
            new MuayeneNotuIstegi(model.Tani, model.Tedavi, model.Notlar),
            adminMi: false,
            veterinerId: veterinerId.Value,
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu tamamlanamadı.");
            model.RandevuBilgisi = await _randevuService.DetayGetirAsync(
                model.RandevuId,
                kullaniciId,
                adminMi: false,
                veterinerId: veterinerId.Value,
                cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = $"{sonuc.Veri!.HayvanAdi} randevusu muayene notuyla tamamlandı.";
        return RedirectToAction(nameof(Index), new { sekme = "gecmis" });
    }
}
