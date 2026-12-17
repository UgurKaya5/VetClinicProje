using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Services;

/// <summary>
/// Evcil hayvan CRUD, fotoğraf yükleme ve sahiplik kurallarını yürüten servis.
/// </summary>
public class EvcilHayvanService : IEvcilHayvanService
{
    public const long MaksimumFotografBayt = 2 * 1024 * 1024;
    private static readonly HashSet<string> IzinliUzantilar = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    };

    private readonly AppDbContext _db;
    private readonly IAsiService _asiService;
    private readonly string _webRootPath;

    public EvcilHayvanService(AppDbContext db, IAsiService asiService, IWebHostEnvironment env)
    {
        _db = db;
        _asiService = asiService;
        _webRootPath = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;
    }

    /// <inheritdoc />
    public async Task<List<EvcilHayvanListeItemViewModel>> KullanicininHayvanlariniGetirAsync(string kullaniciId, CancellationToken cancellationToken = default)
    {
        return await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanListeItemViewModel
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                DogumTarihi = h.DogumTarihi,
                Kilo = h.Kilo,
                FotografYolu = h.FotografYolu,
                SahipAdi = string.IsNullOrWhiteSpace(h.Sahip.AdSoyad) ? (h.Sahip.Email ?? "Üye") : h.Sahip.AdSoyad,
                SahipEposta = h.Sahip.Email,
                AsiSayisi = h.AsiKayitlari.Count,
                RandevuSayisi = h.Randevular.Count
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<EvcilHayvanListeItemViewModel>> TumHayvanlariGetirAsync(CancellationToken cancellationToken = default)
    {
        return await _db.EvcilHayvanlar
            .AsNoTracking()
            .OrderBy(h => h.Sahip.AdSoyad)
            .ThenBy(h => h.Ad)
            .Select(h => new EvcilHayvanListeItemViewModel
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk,
                DogumTarihi = h.DogumTarihi,
                Kilo = h.Kilo,
                FotografYolu = h.FotografYolu,
                SahipAdi = string.IsNullOrWhiteSpace(h.Sahip.AdSoyad) ? (h.Sahip.Email ?? "Üye") : h.Sahip.AdSoyad,
                SahipEposta = h.Sahip.Email,
                AsiSayisi = h.AsiKayitlari.Count,
                RandevuSayisi = h.Randevular.Count
            })
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<EvcilHayvanDetayViewModel?> DetayGetirAsync(
        int id,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == id, cancellationToken);

        if (hayvan is null)
        {
            return null;
        }

        var yetkiliVeterinerMi = false;
        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            if (veterinerId is null)
            {
                return null;
            }

            yetkiliVeterinerMi = await _db.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == id
                               && r.VeterinerId == veterinerId.Value
                               && (r.Durum == RandevuDurumu.Bekliyor
                                   || r.Durum == RandevuDurumu.Onaylandi
                                   || r.Durum == RandevuDurumu.Tamamlandi), cancellationToken);

            if (!yetkiliVeterinerMi)
            {
                return null;
            }
        }
        else if (veterinerId is not null)
        {
            yetkiliVeterinerMi = await _db.Randevular
                .AsNoTracking()
                .AnyAsync(r => r.EvcilHayvanId == id
                               && r.VeterinerId == veterinerId.Value
                               && (r.Durum == RandevuDurumu.Bekliyor
                                   || r.Durum == RandevuDurumu.Onaylandi
                                   || r.Durum == RandevuDurumu.Tamamlandi), cancellationToken);
        }

        var takvimSonuc = await _asiService.TakvimGetirAsync(id, kullaniciId, adminMi, veterinerId, cancellationToken: cancellationToken);
        if (!takvimSonuc.Basarili || takvimSonuc.Veri is null)
        {
            return null;
        }

        var randevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == id)
            .OrderByDescending(r => r.Baslangic)
            .Select(r => new HayvanRandevuOzetViewModel
            {
                Id = r.Id,
                Baslangic = r.Baslangic,
                Bitis = r.Bitis,
                HizmetAdi = r.Hizmet.Ad,
                VeterinerAdi = r.Veteriner.AdSoyad,
                Durum = r.Durum,
                Tani = r.MuayeneNotu != null ? r.MuayeneNotu.Tani : null,
                Tedavi = r.MuayeneNotu != null ? r.MuayeneNotu.Tedavi : null,
                MuayeneNotlari = r.MuayeneNotu != null ? r.MuayeneNotu.Notlar : null
            })
            .ToListAsync(cancellationToken);

        return new EvcilHayvanDetayViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            FotografYolu = hayvan.FotografYolu,
            SahipAdi = string.IsNullOrWhiteSpace(hayvan.Sahip.AdSoyad) ? (hayvan.Sahip.Email ?? "Üye") : hayvan.Sahip.AdSoyad,
            SahipEposta = hayvan.Sahip.Email,
            AsiDuzenleyebilirMi = adminMi || yetkiliVeterinerMi,
            AsiTakvimi = takvimSonuc.Veri,
            Randevular = randevular
        };
    }

    /// <inheritdoc />
    public async Task<EvcilHayvanFormViewModel?> FormGetirAsync(
        int id,
        string kullaniciId,
        bool adminMi = false,
        CancellationToken cancellationToken = default)
    {
        var sorgu = _db.EvcilHayvanlar.AsNoTracking().Include(h => h.Sahip).Where(h => h.Id == id);
        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        var hayvan = await sorgu.FirstOrDefaultAsync(cancellationToken);
        if (hayvan is null)
        {
            return null;
        }

        return new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu,
            SahipBilgisi = string.IsNullOrWhiteSpace(hayvan.Sahip.AdSoyad)
                ? hayvan.Sahip.Email
                : $"{hayvan.Sahip.AdSoyad} ({hayvan.Sahip.Email})"
        };
    }

    /// <inheritdoc />
    public async Task<Sonuc<int>> OlusturAsync(EvcilHayvanFormViewModel model, string kullaniciId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Sonuc<int>.Basarisiz("Oturum bilgisi bulunamadı.");
        }

        var hata = AlanlariDogrula(model);
        if (hata is not null)
        {
            return Sonuc<int>.Basarisiz(hata);
        }

        string? fotografYolu = null;
        if (model.Fotograf is not null && model.Fotograf.Length > 0)
        {
            var fotoSonuc = await FotografKaydetAsync(model.Fotograf, cancellationToken);
            if (!fotoSonuc.Basarili)
            {
                return Sonuc<int>.Basarisiz(fotoSonuc.Hata!);
            }

            fotografYolu = fotoSonuc.Veri;
        }

        var hayvan = new EvcilHayvan
        {
            SahipId = kullaniciId,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi,
            Kilo = model.Kilo,
            FotografYolu = fotografYolu
        };

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<int>.Basari(hayvan.Id);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> GuncelleAsync(
        EvcilHayvanFormViewModel model,
        string kullaniciId,
        bool adminMi = false,
        CancellationToken cancellationToken = default)
    {
        var hata = AlanlariDogrula(model);
        if (hata is not null)
        {
            return Sonuc<bool>.Basarisiz(hata);
        }

        var sorgu = _db.EvcilHayvanlar.Where(h => h.Id == model.Id);
        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        var hayvan = await sorgu.FirstOrDefaultAsync(cancellationToken);
        if (hayvan is null)
        {
            return Sonuc<bool>.Basarisiz("Evcil hayvan bulunamadı.");
        }

        if (model.Fotograf is not null && model.Fotograf.Length > 0)
        {
            var fotoSonuc = await FotografKaydetAsync(model.Fotograf, cancellationToken);
            if (!fotoSonuc.Basarili)
            {
                return Sonuc<bool>.Basarisiz(fotoSonuc.Hata!);
            }

            EskiFotografiSil(hayvan.FotografYolu);
            hayvan.FotografYolu = fotoSonuc.Veri;
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> SilAsync(
        int id,
        string kullaniciId,
        bool adminMi = false,
        CancellationToken cancellationToken = default)
    {
        var sorgu = _db.EvcilHayvanlar.Where(h => h.Id == id);
        if (!adminMi)
        {
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        var hayvan = await sorgu.FirstOrDefaultAsync(cancellationToken);
        if (hayvan is null)
        {
            return Sonuc<bool>.Basarisiz("Evcil hayvan bulunamadı.");
        }

        var randevuVarMi = await _db.Randevular
            .AsNoTracking()
            .AnyAsync(r => r.EvcilHayvanId == id, cancellationToken);

        if (randevuVarMi)
        {
            return Sonuc<bool>.Basarisiz("Bu evcil hayvana bağlı randevu kayıtları bulunduğu için silinemez.");
        }

        var eskiFoto = hayvan.FotografYolu;
        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync(cancellationToken);
        EskiFotografiSil(eskiFoto);
        return Sonuc<bool>.Basari(true);
    }

    private static string? AlanlariDogrula(EvcilHayvanFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Ad) || model.Ad.Trim().Length < 2)
        {
            return "Evcil hayvan adı en az 2 karakter olmalıdır.";
        }

        if (!HayvanTurleri.Liste.Contains(model.Tur?.Trim(), StringComparer.Ordinal))
        {
            return "Lütfen listeden geçerli bir tür seçiniz.";
        }

        if (string.IsNullOrWhiteSpace(model.Irk) || model.Irk.Trim().Length < 2)
        {
            return "Irk bilgisi en az 2 karakter olmalıdır.";
        }

        if (model.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            return "Doğum tarihi gelecekte olamaz.";
        }

        if (model.Kilo < 0.1m || model.Kilo > 200m)
        {
            return "Kilo 0,1 ile 200 kg arasında olmalıdır.";
        }

        return null;
    }

    private async Task<Sonuc<string>> FotografKaydetAsync(IFormFile dosya, CancellationToken cancellationToken)
    {
        if (dosya.Length > MaksimumFotografBayt)
        {
            return Sonuc<string>.Basarisiz("Fotoğraf boyutu en fazla 2 MB olabilir.");
        }

        var uzanti = Path.GetExtension(dosya.FileName);
        if (string.IsNullOrWhiteSpace(uzanti) || !IzinliUzantilar.Contains(uzanti))
        {
            return Sonuc<string>.Basarisiz("Yalnızca JPG, PNG veya WEBP formatında fotoğraf yüklenebilir.");
        }

        if (!await GecerliResimImzasiMiAsync(dosya, uzanti, cancellationToken))
        {
            return Sonuc<string>.Basarisiz("Yüklenen dosya geçerli bir JPG, PNG veya WEBP görseli değil.");
        }

        var klasor = Path.Combine(_webRootPath, "uploads");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti.ToLowerInvariant()}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var stream = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(stream, cancellationToken);

        return Sonuc<string>.Basari($"/uploads/{dosyaAdi}");
    }

    private static async Task<bool> GecerliResimImzasiMiAsync(
        IFormFile dosya,
        string uzanti,
        CancellationToken cancellationToken)
    {
        var baslik = new byte[12];
        await using var oku = dosya.OpenReadStream();
        var okunan = 0;
        while (okunan < baslik.Length)
        {
            var parca = await oku.ReadAsync(baslik.AsMemory(okunan, baslik.Length - okunan), cancellationToken);
            if (parca == 0)
            {
                break;
            }

            okunan += parca;
        }

        var kucukUzanti = uzanti.ToLowerInvariant();
        if (kucukUzanti is ".jpg" or ".jpeg")
        {
            return okunan >= 3
                   && baslik[0] == 0xFF
                   && baslik[1] == 0xD8
                   && baslik[2] == 0xFF;
        }

        if (kucukUzanti == ".png")
        {
            return okunan >= 8
                   && baslik[0] == 0x89
                   && baslik[1] == 0x50
                   && baslik[2] == 0x4E
                   && baslik[3] == 0x47
                   && baslik[4] == 0x0D
                   && baslik[5] == 0x0A
                   && baslik[6] == 0x1A
                   && baslik[7] == 0x0A;
        }

        if (kucukUzanti == ".webp")
        {
            return okunan >= 12
                   && baslik[0] == 'R' && baslik[1] == 'I' && baslik[2] == 'F' && baslik[3] == 'F'
                   && baslik[8] == 'W' && baslik[9] == 'E' && baslik[10] == 'B' && baslik[11] == 'P';
        }

        return false;
    }

    private void EskiFotografiSil(string? goreceliYol)
    {
        if (string.IsNullOrWhiteSpace(goreceliYol) || !goreceliYol.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var dosyaAdi = Path.GetFileName(goreceliYol);
        if (string.IsNullOrWhiteSpace(dosyaAdi))
        {
            return;
        }

        var tamYol = Path.Combine(_webRootPath, "uploads", dosyaAdi);
        if (File.Exists(tamYol))
        {
            File.Delete(tamYol);
        }
    }
}
