using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels;
using VetKlinik.Web.ViewModels.Admin;

namespace VetKlinik.Web.Services;

/// <summary>
/// Veteriner hekim yönetimi ve müsaitlik iş kurallarını yürüten servis.
/// </summary>
public class VeterinerService : IVeterinerService
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ICalismaSaatiService _calismaSaatiService;

    private static readonly DayOfWeek[] HaftaSirasi =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    public VeterinerService(
        AppDbContext db,
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ICalismaSaatiService calismaSaatiService)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
        _calismaSaatiService = calismaSaatiService;
    }

    /// <inheritdoc />
    public async Task<List<VeterinerListeSatiriViewModel>> TumunuGetirAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Veterinerler
            .AsNoTracking()
            .OrderByDescending(v => v.Aktif)
            .ThenBy(v => v.AdSoyad)
            .Select(v => new VeterinerListeSatiriViewModel
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                Unvan = v.Unvan,
                Telefon = v.Telefon,
                HesapEposta = v.Kullanici != null ? v.Kullanici.Email : null,
                Aktif = v.Aktif,
                Uzmanliklar = v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
                MusaitlikSayisi = v.Musaitlikler.Count,
                RandevuSayisi = v.Randevular.Count
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<VeterinerFormViewModel> FormHazirlaAsync(int? id = null, CancellationToken cancellationToken = default)
    {
        var tumHizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderByDescending(h => h.Aktif)
            .ThenBy(h => h.Ad)
            .Select(h => new SecimKutusuItem { Id = h.Id, Ad = h.Ad, Aktif = h.Aktif })
            .ToListAsync(cancellationToken);

        var tumUzmanliklar = await _db.UzmanlikAlanlari
            .AsNoTracking()
            .OrderBy(u => u.Ad)
            .Select(u => new SecimKutusuItem { Id = u.Id, Ad = u.Ad, Aktif = true })
            .ToListAsync(cancellationToken);

        if (id is null)
        {
            return new VeterinerFormViewModel
            {
                TumHizmetler = tumHizmetler,
                TumUzmanliklar = tumUzmanliklar
            };
        }

        var mevcut = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == id.Value, cancellationToken);

        if (mevcut is null)
        {
            return new VeterinerFormViewModel
            {
                Id = -1,
                TumHizmetler = tumHizmetler,
                TumUzmanliklar = tumUzmanliklar
            };
        }

        return new VeterinerFormViewModel
        {
            Id = mevcut.Id,
            AdSoyad = mevcut.AdSoyad,
            Unvan = mevcut.Unvan,
            Telefon = mevcut.Telefon,
            Aktif = mevcut.Aktif,
            MevcutHesapEposta = mevcut.Kullanici?.Email,
            SeciliHizmetIdleri = mevcut.Hizmetler.Select(h => h.Id).ToList(),
            SeciliUzmanlikIdleri = mevcut.UzmanlikAlanlari.Select(u => u.Id).ToList(),
            TumHizmetler = tumHizmetler,
            TumUzmanliklar = tumUzmanliklar
        };
    }

    /// <inheritdoc />
    public async Task<VeterinerListeSatiriViewModel?> OzetGetirAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VeterinerListeSatiriViewModel
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                Unvan = v.Unvan,
                Telefon = v.Telefon,
                HesapEposta = v.Kullanici != null ? v.Kullanici.Email : null,
                Aktif = v.Aktif,
                Uzmanliklar = v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
                MusaitlikSayisi = v.Musaitlikler.Count,
                RandevuSayisi = v.Randevular.Count
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<VeterinerDetayViewModel?> DetayGetirAsync(int id, CancellationToken cancellationToken = default)
    {
        var vet = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

        if (vet is null)
        {
            return null;
        }

        var klinikSaatleri = await _calismaSaatiService.TumunuGetirAsync(cancellationToken);
        var siraSozlugu = HaftaSirasi
            .Select((gun, indeks) => (gun, indeks))
            .ToDictionary(x => x.gun, x => x.indeks);

        var musaitlikler = vet.Musaitlikler
            .OrderBy(m => siraSozlugu.GetValueOrDefault(m.Gun, 99))
            .ThenBy(m => m.Baslangic)
            .Select(m => new MusaitlikSatirViewModel
            {
                Id = m.Id,
                Gun = m.Gun,
                GunAdi = CalismaSaatiService.GunTurkceAdi(m.Gun),
                Baslangic = m.Baslangic,
                Bitis = m.Bitis
            })
            .ToList();

        return new VeterinerDetayViewModel
        {
            Id = vet.Id,
            AdSoyad = vet.AdSoyad,
            Unvan = vet.Unvan,
            Telefon = vet.Telefon,
            HesapEposta = vet.Kullanici?.Email,
            Aktif = vet.Aktif,
            Uzmanliklar = vet.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
            Hizmetler = vet.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
            Musaitlikler = musaitlikler,
            KlinikSaatleri = klinikSaatleri.Gunler,
            YeniMusaitlik = new MusaitlikEkleFormViewModel { VeterinerId = vet.Id }
        };
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> OlusturAsync(VeterinerFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.AdSoyad) || string.IsNullOrWhiteSpace(model.Unvan))
        {
            return Sonuc<int>.Basarisiz("Ad soyad ve unvan alanları zorunludur.");
        }

        var epostaGirildi = !string.IsNullOrWhiteSpace(model.HesapEposta);
        var sifreGirildi = !string.IsNullOrWhiteSpace(model.GeciciSifre);
        if (epostaGirildi != sifreGirildi)
        {
            return Sonuc<int>.Basarisiz("Veteriner hesabı oluşturmak için hem e-posta hem de geçici şifre birlikte girilmelidir.");
        }

        AppUser? olusturulanKullanici = null;
        if (epostaGirildi)
        {
            var eposta = model.HesapEposta!.Trim();
            if (await _userManager.FindByEmailAsync(eposta) is not null)
            {
                return Sonuc<int>.Basarisiz("Bu e-posta adresiyle kayıtlı bir kullanıcı zaten mevcut.");
            }

            olusturulanKullanici = new AppUser
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = model.AdSoyad.Trim(),
                Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
                PhoneNumber = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
                EmailConfirmed = true
            };

            var kullaniciSonuc = await _userManager.CreateAsync(olusturulanKullanici, model.GeciciSifre!);
            if (!kullaniciSonuc.Succeeded)
            {
                var hatalar = string.Join(" ", kullaniciSonuc.Errors.Select(e => e.Description));
                return Sonuc<int>.Basarisiz($"Kullanıcı hesabı oluşturulamadı: {hatalar}");
            }

            if (!await _roleManager.RoleExistsAsync(Roller.Veteriner))
            {
                await _roleManager.CreateAsync(new IdentityRole(Roller.Veteriner));
            }

            var rolSonuc = await _userManager.AddToRoleAsync(olusturulanKullanici, Roller.Veteriner);
            if (!rolSonuc.Succeeded)
            {
                await _userManager.DeleteAsync(olusturulanKullanici);
                return Sonuc<int>.Basarisiz("Kullanıcıya Veteriner rolü atanırken hata oluştu.");
            }
        }

        var seciliHizmetler = await _db.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync(cancellationToken);

        var seciliUzmanliklar = await _db.UzmanlikAlanlari
            .Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id))
            .ToListAsync(cancellationToken);

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad.Trim(),
            Unvan = model.Unvan.Trim(),
            Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim(),
            Aktif = model.Aktif,
            KullaniciId = olusturulanKullanici?.Id,
            Hizmetler = seciliHizmetler,
            UzmanlikAlanlari = seciliUzmanliklar
        };

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(veteriner.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> GuncelleAsync(VeterinerFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.AdSoyad) || string.IsNullOrWhiteSpace(model.Unvan))
        {
            return Sonuc<bool>.Basarisiz("Ad soyad ve unvan alanları zorunludur.");
        }

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.UzmanlikAlanlari)
            .FirstOrDefaultAsync(v => v.Id == model.Id, cancellationToken);

        if (veteriner is null)
        {
            return Sonuc<bool>.Basarisiz("Veteriner hekim bulunamadı.");
        }

        var seciliHizmetler = await _db.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .ToListAsync(cancellationToken);

        var seciliUzmanliklar = await _db.UzmanlikAlanlari
            .Where(u => model.SeciliUzmanlikIdleri.Contains(u.Id))
            .ToListAsync(cancellationToken);

        var pasifeAlindi = veteriner.Aktif && !model.Aktif;
        veteriner.AdSoyad = model.AdSoyad.Trim();
        veteriner.Unvan = model.Unvan.Trim();
        veteriner.Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
        veteriner.Aktif = model.Aktif;

        veteriner.Hizmetler.Clear();
        foreach (var h in seciliHizmetler)
        {
            veteriner.Hizmetler.Add(h);
        }

        veteriner.UzmanlikAlanlari.Clear();
        foreach (var u in seciliUzmanliklar)
        {
            veteriner.UzmanlikAlanlari.Add(u);
        }

        if (pasifeAlindi)
        {
            await BekleyenGelecekRandevulariReddetAsync(veteriner.Id, cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<VeterinerSilmeSonucu>> SilVeyaPasifeAlAsync(int id, CancellationToken cancellationToken = default)
    {
        var veteriner = await _db.Veterinerler.FirstOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (veteriner is null)
        {
            return Sonuc<VeterinerSilmeSonucu>.Basarisiz("Veteriner hekim bulunamadı.");
        }

        var randevuVarMi = await _db.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.VeterinerId == id, cancellationToken);

        if (randevuVarMi)
        {
            veteriner.Aktif = false;
            await BekleyenGelecekRandevulariReddetAsync(veteriner.Id, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return Sonuc<VeterinerSilmeSonucu>.Basari(new VeterinerSilmeSonucu(
                PasifeAlindi: true,
                Mesaj: $"\"{veteriner.AdSoyad}\" hekimine bağlı randevular bulunduğu için silinmedi; pasife alındı ve ileri tarihli bekleyen randevuları kapatıldı."));
        }

        _db.Veterinerler.Remove(veteriner);
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<VeterinerSilmeSonucu>.Basari(new VeterinerSilmeSonucu(
            PasifeAlindi: false,
            Mesaj: $"\"{veteriner.AdSoyad}\" kaydı kalıcı olarak silindi."));
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> MusaitlikEkleAsync(MusaitlikEkleFormViewModel model, CancellationToken cancellationToken = default)
    {
        var hekimVarMi = await _db.Veterinerler
            .AsNoTracking()
            .AnyAsync(v => v.Id == model.VeterinerId, cancellationToken);

        if (!hekimVarMi)
        {
            return Sonuc<int>.Basarisiz("Veteriner hekim bulunamadı.");
        }

        if (model.Bitis <= model.Baslangic)
        {
            return Sonuc<int>.Basarisiz("Bitiş saati başlangıç saatinden büyük olmalıdır.");
        }

        var gunAdi = CalismaSaatiService.GunTurkceAdi(model.Gun);
        var klinikSaati = await _db.CalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Gun == model.Gun, cancellationToken);

        if (klinikSaati is null || klinikSaati.KapaliMi)
        {
            return Sonuc<int>.Basarisiz($"Klinik {gunAdi} günü kapalı olduğu için müsaitlik eklenemez.");
        }

        if (model.Baslangic < klinikSaati.Acilis || model.Bitis > klinikSaati.Kapanis)
        {
            return Sonuc<int>.Basarisiz(
                $"Müsaitlik aralığı {gunAdi} klinik çalışma saatleri ({klinikSaati.Acilis:HH:mm}–{klinikSaati.Kapanis:HH:mm}) içinde olmalıdır.");
        }

        // Aynı gün kendi aralıklarıyla kesişim kontrolü (uç uca bitişik aralıklar çakışma sayılmaz)
        var cakisan = await _db.Musaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == model.VeterinerId && m.Gun == model.Gun)
            .FirstOrDefaultAsync(m => model.Baslangic < m.Bitis && model.Bitis > m.Baslangic, cancellationToken);

        if (cakisan is not null)
        {
            return Sonuc<int>.Basarisiz(
                $"{gunAdi} günü {cakisan.Baslangic:HH:mm}–{cakisan.Bitis:HH:mm} aralığıyla çakışma var.");
        }

        var yeni = new Musaitlik
        {
            VeterinerId = model.VeterinerId,
            Gun = model.Gun,
            Baslangic = model.Baslangic,
            Bitis = model.Bitis
        };

        _db.Musaitlikler.Add(yeni);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(yeni.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> MusaitlikSilAsync(int veterinerId, int musaitlikId, CancellationToken cancellationToken = default)
    {
        var kayit = await _db.Musaitlikler
            .FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == veterinerId, cancellationToken);

        if (kayit is null)
        {
            return Sonuc<bool>.Basarisiz("Müsaitlik kaydı bulunamadı.");
        }

        _db.Musaitlikler.Remove(kayit);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<List<HekimKartViewModel>> AktifHekimleriGetirAsync(CancellationToken cancellationToken = default)
    {
        var hekimler = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Aktif)
            .Include(v => v.UzmanlikAlanlari)
            .Include(v => v.Hizmetler.Where(h => h.Aktif))
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync(cancellationToken);

        var siraSozlugu = HaftaSirasi
            .Select((gun, indeks) => (gun, indeks))
            .ToDictionary(x => x.gun, x => x.indeks);

        return hekimler.Select(v => new HekimKartViewModel
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            Unvan = v.Unvan,
            BasHarfler = BasHarfleriGetir(v.AdSoyad),
            Uzmanliklar = v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
            Hizmetler = v.Hizmetler.OrderBy(h => h.Ad).Select(h => h.Ad).ToList(),
            CalismaGunleri = v.Musaitlikler
                .Select(m => m.Gun)
                .Distinct()
                .OrderBy(g => siraSozlugu.GetValueOrDefault(g, 99))
                .Select(CalismaSaatiService.GunTurkceAdi)
                .ToList()
        }).ToList();
    }

    /// <inheritdoc />
    public async Task<AnaSayfaViewModel> AnaSayfaVerisiGetirAsync(CancellationToken cancellationToken = default)
    {
        var klinikSaatleri = await _calismaSaatiService.TumunuGetirAsync(cancellationToken);
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .Where(h => h.Aktif)
            .OrderBy(h => h.Id)
            .Select(h => new AnaSayfaHizmetItem
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret
            })
            .ToListAsync(cancellationToken);

        var hekimler = await AktifHekimleriGetirAsync(cancellationToken);

        return new AnaSayfaViewModel
        {
            KlinikSaatleri = klinikSaatleri.Gunler,
            Hizmetler = hizmetler,
            Hekimler = hekimler
        };
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VeterinerApiDto>> ApiListeleAsync(
        string? uzmanlik = null,
        int? hizmetId = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Aktif);

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value && h.Aktif));
        }

        var hekimler = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.Unvan,
                Uzmanliklar = v.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                Hizmetler = v.Hizmetler
                    .Where(h => h.Aktif)
                    .OrderBy(h => h.Ad)
                    .Select(h => new VeterinerHizmetOzetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
                    .ToList(),
                Musaitlikler = v.Musaitlikler.Select(m => new { m.Gun, m.Baslangic, m.Bitis }).ToList()
            })
            .ToListAsync(cancellationToken);

        var trKultur = new CultureInfo("tr-TR");
        var arananUzmanlik = uzmanlik?.Trim();

        if (!string.IsNullOrWhiteSpace(arananUzmanlik))
        {
            hekimler = hekimler
                .Where(h => h.Uzmanliklar.Any(u =>
                    trKultur.CompareInfo.IndexOf(u, arananUzmanlik, CompareOptions.IgnoreCase) >= 0))
                .ToList();
        }

        return hekimler.Select(v => new VeterinerApiDto(
            v.Id,
            v.AdSoyad,
            v.Unvan,
            v.Uzmanliklar,
            v.Hizmetler,
            v.Musaitlikler
                .OrderBy(m => Array.IndexOf(HaftaSirasi, m.Gun))
                .ThenBy(m => m.Baslangic)
                .Select(m => new VeterinerMusaitlikOzetDto(
                    m.Gun,
                    CalismaSaatiService.GunTurkceAdi(m.Gun),
                    m.Baslangic.ToString("HH:mm"),
                    m.Bitis.ToString("HH:mm")))
                .ToList())).ToList();
    }

    /// <inheritdoc />
    public async Task<VeterinerApiDto?> ApiDetayGetirAsync(int id, CancellationToken cancellationToken = default)
    {
        var v = await _db.Veterinerler
            .AsNoTracking()
            .Where(x => x.Id == id && x.Aktif)
            .Select(x => new
            {
                x.Id,
                x.AdSoyad,
                x.Unvan,
                Uzmanliklar = x.UzmanlikAlanlari.OrderBy(u => u.Ad).Select(u => u.Ad).ToList(),
                Hizmetler = x.Hizmetler
                    .Where(h => h.Aktif)
                    .OrderBy(h => h.Ad)
                    .Select(h => new VeterinerHizmetOzetDto(h.Id, h.Ad, h.SureDakika, h.Ucret))
                    .ToList(),
                Musaitlikler = x.Musaitlikler.Select(m => new { m.Gun, m.Baslangic, m.Bitis }).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (v is null)
        {
            return null;
        }

        return new VeterinerApiDto(
            v.Id,
            v.AdSoyad,
            v.Unvan,
            v.Uzmanliklar,
            v.Hizmetler,
            v.Musaitlikler
                .OrderBy(m => Array.IndexOf(HaftaSirasi, m.Gun))
                .ThenBy(m => m.Baslangic)
                .Select(m => new VeterinerMusaitlikOzetDto(
                    m.Gun,
                    CalismaSaatiService.GunTurkceAdi(m.Gun),
                    m.Baslangic.ToString("HH:mm"),
                    m.Bitis.ToString("HH:mm")))
                .ToList());
    }

    private static string BasHarfleriGetir(string adSoyad)
    {
        var parcalar = adSoyad
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.EndsWith('.'))
            .ToList();

        if (parcalar.Count == 0)
        {
            return "VH";
        }

        if (parcalar.Count == 1)
        {
            return parcalar[0][..Math.Min(2, parcalar[0].Length)].ToUpperInvariant();
        }

        return $"{char.ToUpperInvariant(parcalar[0][0])}{char.ToUpperInvariant(parcalar[^1][0])}";
    }

    private async Task BekleyenGelecekRandevulariReddetAsync(int veterinerId, CancellationToken cancellationToken)
    {
        var simdi = DateTime.Now;
        var bekleyenler = await _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                        && r.Durum == RandevuDurumu.Bekliyor
                        && r.Baslangic > simdi)
            .ToListAsync(cancellationToken);

        foreach (var randevu in bekleyenler)
        {
            randevu.Durum = RandevuDurumu.Reddedildi;
            randevu.RedNedeni = "İlgili veteriner hekim pasife alındığı için randevu otomatik reddedildi.";
        }
    }
}
