using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde veteriner hekim CRUD ve müsaitlik yönetimi için ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly IVeterinerService _veterinerService;

    public VeterinerController(IVeterinerService veterinerService)
    {
        _veterinerService = veterinerService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var liste = await _veterinerService.TumunuGetirAsync(cancellationToken);
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> Olustur(CancellationToken cancellationToken)
    {
        var model = await _veterinerService.FormHazirlaAsync(cancellationToken: cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(VeterinerFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriYukleAsync(model, cancellationToken);
            return View(model);
        }

        var sonuc = await _veterinerService.OlusturAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Veteriner hekim oluşturulamadı.");
            await SecenekleriYukleAsync(model, cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.AdSoyad.Trim()}\" başarıyla eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri });
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken)
    {
        var model = await _veterinerService.FormHazirlaAsync(id, cancellationToken);
        if (model.Id < 0)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(VeterinerFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await SecenekleriYukleAsync(model, cancellationToken);
            return View(model);
        }

        var sonuc = await _veterinerService.GuncelleAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Veteriner hekim güncellenemedi.");
            await SecenekleriYukleAsync(model, cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = $"\"{model.AdSoyad.Trim()}\" bilgileri güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Detay(int id, CancellationToken cancellationToken)
    {
        var detay = await _veterinerService.DetayGetirAsync(id, cancellationToken);
        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleFormViewModel model, CancellationToken cancellationToken)
    {
        var sonuc = await _veterinerService.MusaitlikEkleAsync(model, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Müsaitlik eklenemedi.";
        }
        else
        {
            TempData["BasariMesaji"] =
                $"{CalismaSaatiService.GunTurkceAdi(model.Gun)} {model.Baslangic:HH:mm}–{model.Bitis:HH:mm} müsaitlik aralığı eklendi.";
        }

        return RedirectToAction(nameof(Detay), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int veterinerId, int musaitlikId, CancellationToken cancellationToken)
    {
        var sonuc = await _veterinerService.MusaitlikSilAsync(veterinerId, musaitlikId, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Müsaitlik silinemedi.";
        }
        else
        {
            TempData["BasariMesaji"] = "Müsaitlik aralığı kaldırıldı.";
        }

        return RedirectToAction(nameof(Detay), new { id = veterinerId });
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken)
    {
        var ozet = await _veterinerService.OzetGetirAsync(id, cancellationToken);
        if (ozet is null)
        {
            return NotFound();
        }

        return View(ozet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken)
    {
        var sonuc = await _veterinerService.SilVeyaPasifeAlAsync(id, cancellationToken);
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

    private async Task SecenekleriYukleAsync(VeterinerFormViewModel model, CancellationToken cancellationToken)
    {
        var hazir = await _veterinerService.FormHazirlaAsync(cancellationToken: cancellationToken);
        model.TumHizmetler = hazir.TumHizmetler;
        model.TumUzmanliklar = hazir.TumUzmanliklar;
    }
}
