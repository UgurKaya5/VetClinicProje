using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

/// <summary>
/// Üyelerin randevu oluşturma ("Randevu Al"), listeleme ("Randevularım"), detay ve iptal işlemleri için ince controller.
/// Tüm çakışma, müsaitlik ve sahiplik kuralları RandevuService ve MusaitlikService içindedir.
/// </summary>
[Authorize]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly ICurrentUserService _currentUser;

    public RandevuController(
        IRandevuService randevuService,
        IEvcilHayvanService hayvanService,
        IHizmetService hizmetService,
        ICurrentUserService currentUser)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Üyenin kendi evcil hayvanlarına ait tüm randevuları listeler ("Randevularım").
    /// </summary>
    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var randevular = await _randevuService.UyeninRandevulariAsync(kullaniciId, cancellationToken);
        return View(randevular);
    }

    /// <summary>
    /// Üyenin yeni randevu oluşturacağı "Randevu Al" ekranını hazırlar.
    /// </summary>
    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(int? hayvanId = null, int? hizmetId = null, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var varsayilanTarih = DateOnly.FromDateTime(DateTime.Today);
        if (varsayilanTarih.DayOfWeek == DayOfWeek.Sunday)
        {
            varsayilanTarih = varsayilanTarih.AddDays(1);
        }

        var model = new RandevuAlViewModel
        {
            Tarih = varsayilanTarih
        };

        await SecenekleriDoldurAsync(model, kullaniciId, cancellationToken);

        if (hayvanId.HasValue && model.Hayvanlar.Any(h => h.Id == hayvanId.Value))
        {
            model.EvcilHayvanId = hayvanId.Value;
        }
        else if (model.Hayvanlar.Count == 1)
        {
            model.EvcilHayvanId = model.Hayvanlar[0].Id;
        }

        if (hizmetId.HasValue && model.Hizmetler.Any(h => h.Id == hizmetId.Value))
        {
            model.HizmetId = hizmetId.Value;
        }

        return View(model);
    }

    /// <summary>
    /// Seçilen evcil hayvan, hizmet, hekim ve tarih-saat için sunucu tarafında tüm kuralları doğrulayarak randevu oluşturur.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuAlViewModel model, CancellationToken cancellationToken)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        TimeOnly parsedSaat = default;
        if (!string.IsNullOrWhiteSpace(model.Saat)
            && !TimeOnly.TryParseExact(model.Saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedSaat))
        {
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir randevu saati seçiniz.");
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model, kullaniciId, cancellationToken);
            return View(model);
        }

        var baslangic = model.Tarih.ToDateTime(parsedSaat);
        var istek = new RandevuOlusturIstegi(
            model.EvcilHayvanId,
            model.HizmetId,
            model.VeterinerId,
            baslangic,
            model.SahipNotu);

        var sonuc = await _randevuService.OlusturAsync(istek, kullaniciId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu oluşturulamadı.");
            await SecenekleriDoldurAsync(model, kullaniciId, cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] =
            $"{sonuc.Veri!.HayvanAdi} için {sonuc.Veri.Baslangic:dd.MM.yyyy HH:mm} randevunuz oluşturuldu ve onay bekliyor.";
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri.Id });
    }

    /// <summary>
    /// Randevu detayını sahiplik/rol kontrolüyle gösterir; yetkisiz veya başkasının kaydı için 404 döner.
    /// </summary>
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

        var detay = await _randevuService.DetayGetirAsync(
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

    /// <summary>
    /// Üyenin kendi gelecekteki bekleyen veya onaylı randevusunu iptal eder.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var kullaniciId = _currentUser.KullaniciId;
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Challenge();
        }

        var sonuc = await _randevuService.IptalEtAsync(id, kullaniciId, cancellationToken: cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu iptal edilemedi.";
        }
        else
        {
            TempData["BasariMesaji"] = "Randevunuz iptal edildi.";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task SecenekleriDoldurAsync(
        RandevuAlViewModel model,
        string kullaniciId,
        CancellationToken cancellationToken)
    {
        var hayvanlar = await _hayvanService.KullanicininHayvanlariniGetirAsync(kullaniciId, cancellationToken);
        model.Hayvanlar = hayvanlar
            .Select(h => new EvcilHayvanSecenekItem(h.Id, h.Ad, h.Tur, h.Irk))
            .ToList();

        var hizmetler = await _hizmetService.TumunuGetirAsync(cancellationToken);
        model.Hizmetler = hizmetler
            .Where(h => h.Aktif)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenekItem(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToList();
    }
}
