using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Areas.Admin.Controllers;

/// <summary>
/// Admin panelinde tüm randevuların filtrelenmesi, onay/ret, muayene notu, düzenleme ve silme işlemlerini yöneten ince controller.
/// </summary>
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RandevuController : Controller
{
    private readonly IRandevuService _randevuService;
    private readonly IVeterinerService _veterinerService;
    private readonly IHizmetService _hizmetService;
    private readonly ICurrentUserService _currentUser;

    public RandevuController(
        IRandevuService randevuService,
        IVeterinerService veterinerService,
        IHizmetService hizmetService,
        ICurrentUserService currentUser)
    {
        _randevuService = randevuService;
        _veterinerService = veterinerService;
        _hizmetService = hizmetService;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Durum, tarih aralığı ve veteriner hekim filtreleriyle tüm randevuları listeler.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index(
        RandevuDurumu? durum = null,
        DateOnly? baslangicTarihi = null,
        DateOnly? bitisTarihi = null,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var filtre = new RandevuFiltreIstegi(durum, baslangicTarihi, bitisTarihi, veterinerId);
        var randevular = await _randevuService.AdminListeleAsync(filtre, cancellationToken);
        var veterinerler = await _veterinerService.TumunuGetirAsync(cancellationToken);

        var model = new AdminRandevuListeViewModel
        {
            Durum = durum,
            BaslangicTarihi = baslangicTarihi,
            BitisTarihi = bitisTarihi,
            VeterinerId = veterinerId,
            Randevular = randevular,
            Veterinerler = veterinerler
                .Select(v => new SecimKutusuItem { Id = v.Id, Ad = v.AdSoyad, Aktif = v.Aktif })
                .ToList()
        };

        return View(model);
    }

    /// <summary>
    /// Tek bir randevunun tüm detaylarını, ret nedenini veya muayene notunu gösterir.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Detay(int id, CancellationToken cancellationToken = default)
    {
        var detay = await _randevuService.DetayGetirAsync(
            id,
            _currentUser.KullaniciId ?? string.Empty,
            adminMi: true,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    /// <summary>
    /// Bekleyen bir randevuyu yönetici yetkisiyle onaylar.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, adminMi: true, veterinerId: null, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu onaylanamadı.";
        }
        else
        {
            TempData["BasariMesaji"] = $"Randevu #{id} onaylandı.";
        }

        return YonlendirVeyaListe(returnUrl);
    }

    /// <summary>
    /// Bekleyen bir randevuyu zorunlu ret nedeni ile reddeder.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id, string redNedeni, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        var sonuc = await _randevuService.ReddetAsync(id, redNedeni, adminMi: true, veterinerId: null, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu reddedilemedi.";
        }
        else
        {
            TempData["BilgiMesaji"] = $"Randevu #{id} reddedildi.";
        }

        return YonlendirVeyaListe(returnUrl);
    }

    /// <summary>
    /// Başlangıç saati geçmiş onaylı bir randevuyu muayene notuyla tamamlama ekranını açar.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Tamamla(int id, CancellationToken cancellationToken = default)
    {
        var detay = await _randevuService.DetayGetirAsync(
            id,
            _currentUser.KullaniciId ?? string.Empty,
            adminMi: true,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        if (detay.Durum != RandevuDurumu.Onaylandi || detay.Baslangic > DateTime.Now)
        {
            TempData["HataMesaji"] = "Yalnızca başlangıç saati gelmiş onaylı randevular tamamlanabilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        return View(new MuayeneNotuFormViewModel
        {
            RandevuId = detay.Id,
            RandevuBilgisi = detay
        });
    }

    /// <summary>
    /// Yönetici yetkisiyle onaylı randevuyu muayene notuyla tamamlar.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Tamamla(MuayeneNotuFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            model.RandevuBilgisi = await _randevuService.DetayGetirAsync(
                model.RandevuId,
                _currentUser.KullaniciId ?? string.Empty,
                adminMi: true,
                cancellationToken: cancellationToken);
            return View(model);
        }

        var sonuc = await _randevuService.TamamlaAsync(
            model.RandevuId,
            new MuayeneNotuIstegi(model.Tani, model.Tedavi, model.Notlar),
            adminMi: true,
            veterinerId: null,
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu tamamlanamadı.");
            model.RandevuBilgisi = await _randevuService.DetayGetirAsync(
                model.RandevuId,
                _currentUser.KullaniciId ?? string.Empty,
                adminMi: true,
                cancellationToken: cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = $"Randevu #{model.RandevuId} muayene notuyla tamamlandı.";
        return RedirectToAction(nameof(Detay), new { id = model.RandevuId });
    }

    /// <summary>
    /// Bekleyen veya onaylı bir randevuyu yeniden planlama / düzenleme formunu açar.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, CancellationToken cancellationToken = default)
    {
        var detay = await _randevuService.DetayGetirAsync(
            id,
            _currentUser.KullaniciId ?? string.Empty,
            adminMi: true,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        if (detay.Durum != RandevuDurumu.Bekliyor && detay.Durum != RandevuDurumu.Onaylandi)
        {
            TempData["HataMesaji"] = "Yalnızca onay bekleyen veya onaylanmış randevular düzenlenebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var model = new AdminRandevuDuzenleViewModel
        {
            Id = detay.Id,
            HizmetId = detay.HizmetId,
            VeterinerId = detay.VeterinerId,
            Tarih = DateOnly.FromDateTime(detay.Baslangic),
            Saat = detay.Baslangic.ToString("HH:mm"),
            SahipNotu = detay.SahipNotu,
            HayvanAdi = detay.HayvanAdi,
            SahipAdSoyad = detay.SahipAdSoyad,
            DurumMetni = detay.DurumMetni
        };

        await DuzenleSecenekleriniDoldurAsync(model, cancellationToken);
        return View(model);
    }

    /// <summary>
    /// Randevunun hizmet, hekim veya tarih-saat bilgisini RandevuService çakışma kontrolüyle günceller.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(AdminRandevuDuzenleViewModel model, CancellationToken cancellationToken = default)
    {
        if (!TimeOnly.TryParseExact(model.Saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedSaat))
        {
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir başlangıç saati giriniz (SS:DD).");
        }

        if (!ModelState.IsValid)
        {
            await DuzenleSecenekleriniDoldurAsync(model, cancellationToken);
            return View(model);
        }

        var baslangic = model.Tarih.ToDateTime(parsedSaat);
        var sonuc = await _randevuService.GuncelleAsync(
            new RandevuGuncelleIstegi(model.Id, model.HizmetId, model.VeterinerId, baslangic, model.SahipNotu),
            cancellationToken: cancellationToken);

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Hata ?? "Randevu güncellenemedi.");
            await DuzenleSecenekleriniDoldurAsync(model, cancellationToken);
            return View(model);
        }

        TempData["BasariMesaji"] = $"Randevu #{model.Id} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = model.Id });
    }

    /// <summary>
    /// Randevu silme onay sayfasını gösterir.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Sil(int id, CancellationToken cancellationToken = default)
    {
        var detay = await _randevuService.DetayGetirAsync(
            id,
            _currentUser.KullaniciId ?? string.Empty,
            adminMi: true,
            cancellationToken: cancellationToken);

        if (detay is null)
        {
            return NotFound();
        }

        return View(detay);
    }

    /// <summary>
    /// Onaylanan randevu kaydını kalıcı olarak siler.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id, CancellationToken cancellationToken = default)
    {
        var sonuc = await _randevuService.SilAsync(id, cancellationToken);
        if (!sonuc.Basarili)
        {
            TempData["HataMesaji"] = sonuc.Hata ?? "Randevu silinemedi.";
        }
        else
        {
            TempData["BasariMesaji"] = $"Randevu #{id} silindi.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task DuzenleSecenekleriniDoldurAsync(AdminRandevuDuzenleViewModel model, CancellationToken cancellationToken)
    {
        var detay = await _randevuService.DetayGetirAsync(
            model.Id,
            _currentUser.KullaniciId ?? string.Empty,
            adminMi: true,
            cancellationToken: cancellationToken);
        if (detay is not null)
        {
            model.HayvanAdi = detay.HayvanAdi;
            model.SahipAdSoyad = detay.SahipAdSoyad;
            model.DurumMetni = detay.DurumMetni;
        }

        var hizmetler = await _hizmetService.TumunuGetirAsync(cancellationToken);
        model.Hizmetler = hizmetler
            .Where(h => h.Aktif || h.Id == model.HizmetId)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenekItem(h.Id, h.Ad, h.SureDakika, h.Ucret))
            .ToList();

        var veterinerler = await _veterinerService.TumunuGetirAsync(cancellationToken);
        model.Veterinerler = veterinerler
            .Where(v => v.Aktif || v.Id == model.VeterinerId)
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SecimKutusuItem { Id = v.Id, Ad = v.AdSoyad, Aktif = v.Aktif })
            .ToList();
    }

    private IActionResult YonlendirVeyaListe(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }
}
