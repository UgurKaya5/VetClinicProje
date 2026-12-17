using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>
/// Randevu oluşturma, çakışma doğrulama, durum geçişleri ve sorgulama iş kurallarının tek kaynağı.
/// </summary>
public class RandevuService : IRandevuService
{
    private static readonly SemaphoreSlim RandevuYazmaKilidi = new(1, 1);

    private readonly AppDbContext _db;
    private readonly IMusaitlikService _musaitlikService;

    public RandevuService(AppDbContext db, IMusaitlikService musaitlikService)
    {
        _db = db;
        _musaitlikService = musaitlikService;
    }

    /// <summary>
    /// Randevu durumunun Türkçe görüntüleme metnini döner.
    /// </summary>
    public static string DurumTurkceAdi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => durum.ToString()
    };

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> OlusturAsync(
        RandevuOlusturIstegi istek,
        string kullaniciId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu oluşturmak için oturum açmalısınız.");
        }

        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(h => h.Sahip)
            .FirstOrDefaultAsync(h => h.Id == istek.EvcilHayvanId && h.SahipId == kullaniciId, cancellationToken);

        if (hayvan is null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Seçilen evcil hayvan bulunamadı veya size ait değil.");
        }

        var temizNot = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim();
        if (temizNot is not null && temizNot.Length > 500)
        {
            return Sonuc<RandevuDto>.Basarisiz("Sahip notu en fazla 500 karakter olabilir.");
        }

        var referansSimdi = simdi ?? DateTime.Now;

        await RandevuYazmaKilidi.WaitAsync(cancellationToken);
        try
        {
            var dogrulama = await RandevuKurallariniDogrulaAsync(
                hayvan,
                istek.HizmetId,
                istek.VeterinerId,
                istek.Baslangic,
                referansSimdi,
                haricRandevuId: null,
                cancellationToken);

            if (!dogrulama.Basarili)
            {
                return Sonuc<RandevuDto>.Basarisiz(dogrulama.Hata!);
            }

            var (hizmet, veteriner, bitis) = dogrulama.Veri;

            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veteriner.Id,
                HizmetId = hizmet.Id,
                Baslangic = istek.Baslangic,
                Bitis = bitis,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                SahipNotu = temizNot,
                OlusturmaTarihi = referansSimdi
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync(cancellationToken);

            return Sonuc<RandevuDto>.Basari(new RandevuDto(
                randevu.Id,
                hayvan.Id,
                hayvan.Ad,
                hayvan.Tur,
                hayvan.SahipId,
                hayvan.Sahip.AdSoyad,
                veteriner.Id,
                veteriner.AdSoyad,
                veteriner.Unvan,
                hizmet.Id,
                hizmet.Ad,
                randevu.Baslangic,
                randevu.Bitis,
                randevu.SureDakika,
                randevu.Ucret,
                randevu.Durum,
                DurumTurkceAdi(randevu.Durum),
                randevu.RedNedeni,
                randevu.SahipNotu,
                randevu.OlusturmaTarihi,
                MuayeneNotu: null));
        }
        finally
        {
            RandevuYazmaKilidi.Release();
        }
    }

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> OnaylaAsync(
        int randevuId,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken = default)
    {
        var randevu = await RandevuyuDetaylaGetirAsync(randevuId, cancellationToken);
        if (randevu is null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        if (!YonetimYetkisiVarMi(randevu, adminMi, veterinerId))
        {
            return Sonuc<RandevuDto>.Basarisiz("Bu randevu üzerinde işlem yapma yetkiniz yok.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return Sonuc<RandevuDto>.Basarisiz("Yalnızca onay bekleyen randevular onaylanabilir.");
        }

        if (!randevu.Veteriner.Aktif)
        {
            return Sonuc<RandevuDto>.Basarisiz("Pasif durumdaki veteriner hekime ait randevu onaylanamaz.");
        }

        if (!randevu.Hizmet.Aktif)
        {
            return Sonuc<RandevuDto>.Basarisiz("Pasif durumdaki hizmete ait randevu onaylanamaz.");
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<RandevuDto>.Basari(DtoyaCevir(randevu));
    }

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> ReddetAsync(
        int randevuId,
        string redNedeni,
        bool adminMi,
        int? veterinerId,
        CancellationToken cancellationToken = default)
    {
        var temizNeden = redNedeni?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(temizNeden))
        {
            return Sonuc<RandevuDto>.Basarisiz("Ret nedeni zorunludur.");
        }

        if (temizNeden.Length > 400)
        {
            return Sonuc<RandevuDto>.Basarisiz("Ret nedeni en fazla 400 karakter olabilir.");
        }

        var randevu = await RandevuyuDetaylaGetirAsync(randevuId, cancellationToken);
        if (randevu is null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        if (!YonetimYetkisiVarMi(randevu, adminMi, veterinerId))
        {
            return Sonuc<RandevuDto>.Basarisiz("Bu randevu üzerinde işlem yapma yetkiniz yok.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return Sonuc<RandevuDto>.Basarisiz("Yalnızca onay bekleyen randevular reddedilebilir.");
        }

        randevu.Durum = RandevuDurumu.Reddedildi;
        randevu.RedNedeni = temizNeden;
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<RandevuDto>.Basari(DtoyaCevir(randevu));
    }

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> IptalEtAsync(
        int randevuId,
        string kullaniciId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        var randevu = await RandevuyuDetaylaGetirAsync(randevuId, cancellationToken);
        if (randevu is null || randevu.EvcilHayvan.SahipId != kullaniciId)
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return Sonuc<RandevuDto>.Basarisiz("Yalnızca onay bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        var referansSimdi = simdi ?? DateTime.Now;
        if (randevu.Baslangic <= referansSimdi)
        {
            return Sonuc<RandevuDto>.Basarisiz("Başlangıç saati geçmiş randevular iptal edilemez.");
        }

        randevu.Durum = RandevuDurumu.IptalEdildi;
        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<RandevuDto>.Basari(DtoyaCevir(randevu));
    }

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> TamamlaAsync(
        int randevuId,
        MuayeneNotuIstegi notIstegi,
        bool adminMi,
        int? veterinerId,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default)
    {
        var temizTani = notIstegi.Tani?.Trim() ?? string.Empty;
        var temizTedavi = notIstegi.Tedavi?.Trim() ?? string.Empty;
        var temizNotlar = string.IsNullOrWhiteSpace(notIstegi.Notlar) ? null : notIstegi.Notlar.Trim();

        if (string.IsNullOrWhiteSpace(temizTani))
        {
            return Sonuc<RandevuDto>.Basarisiz("Tanı alanı zorunludur.");
        }

        if (temizTani.Length > 400)
        {
            return Sonuc<RandevuDto>.Basarisiz("Tanı alanı en fazla 400 karakter olabilir.");
        }

        if (string.IsNullOrWhiteSpace(temizTedavi))
        {
            return Sonuc<RandevuDto>.Basarisiz("Tedavi alanı zorunludur.");
        }

        if (temizTedavi.Length > 1000)
        {
            return Sonuc<RandevuDto>.Basarisiz("Tedavi alanı en fazla 1000 karakter olabilir.");
        }

        if (temizNotlar is not null && temizNotlar.Length > 1000)
        {
            return Sonuc<RandevuDto>.Basarisiz("Muayene notları en fazla 1000 karakter olabilir.");
        }

        var randevu = await RandevuyuDetaylaGetirAsync(randevuId, cancellationToken);
        if (randevu is null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        if (!YonetimYetkisiVarMi(randevu, adminMi, veterinerId))
        {
            return Sonuc<RandevuDto>.Basarisiz("Bu randevu üzerinde işlem yapma yetkiniz yok.");
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return Sonuc<RandevuDto>.Basarisiz("Yalnızca onaylanmış randevular tamamlanabilir.");
        }

        var referansSimdi = simdi ?? DateTime.Now;
        if (randevu.Baslangic > referansSimdi)
        {
            return Sonuc<RandevuDto>.Basarisiz("Başlangıç saati henüz gelmemiş bir randevu tamamlanamaz.");
        }

        if (randevu.MuayeneNotu is not null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Bu randevu için muayene notu zaten girilmiş.");
        }

        randevu.Durum = RandevuDurumu.Tamamlandi;
        randevu.MuayeneNotu = new MuayeneNotu
        {
            RandevuId = randevu.Id,
            Tani = temizTani,
            Tedavi = temizTedavi,
            Notlar = temizNotlar,
            Tarih = referansSimdi
        };

        await _db.SaveChangesAsync(cancellationToken);

        return Sonuc<RandevuDto>.Basari(DtoyaCevir(randevu));
    }

    /// <inheritdoc />
    public async Task<Sonuc<RandevuDto>> GuncelleAsync(
        RandevuGuncelleIstegi istek,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .FirstOrDefaultAsync(r => r.Id == istek.Id, cancellationToken);
        if (randevu is null)
        {
            return Sonuc<RandevuDto>.Basarisiz("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return Sonuc<RandevuDto>.Basarisiz("Yalnızca onay bekleyen veya onaylanmış randevular düzenlenebilir.");
        }

        var temizNot = string.IsNullOrWhiteSpace(istek.SahipNotu) ? null : istek.SahipNotu.Trim();
        if (temizNot is not null && temizNot.Length > 500)
        {
            return Sonuc<RandevuDto>.Basarisiz("Sahip notu en fazla 500 karakter olabilir.");
        }

        var referansSimdi = simdi ?? DateTime.Now;

        await RandevuYazmaKilidi.WaitAsync(cancellationToken);
        try
        {
            var dogrulama = await RandevuKurallariniDogrulaAsync(
                randevu.EvcilHayvan,
                istek.HizmetId,
                istek.VeterinerId,
                istek.Baslangic,
                referansSimdi,
                haricRandevuId: randevu.Id,
                cancellationToken);

            if (!dogrulama.Basarili)
            {
                return Sonuc<RandevuDto>.Basarisiz(dogrulama.Hata!);
            }

            var (hizmet, veteriner, bitis) = dogrulama.Veri;

            randevu.HizmetId = hizmet.Id;
            randevu.VeterinerId = veteriner.Id;
            randevu.Baslangic = istek.Baslangic;
            randevu.Bitis = bitis;
            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;
            randevu.SahipNotu = temizNot;

            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            RandevuYazmaKilidi.Release();
        }

        var guncel = await DetayliSorgu()
            .FirstAsync(r => r.Id == randevu.Id, cancellationToken);

        return Sonuc<RandevuDto>.Basari(DtoyaCevir(guncel));
    }

    /// <inheritdoc />
    public async Task<Sonuc<bool>> SilAsync(int randevuId, CancellationToken cancellationToken = default)
    {
        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);
        if (randevu is null)
        {
            return Sonuc<bool>.Basarisiz("Randevu bulunamadı.");
        }

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync(cancellationToken);
        return Sonuc<bool>.Basari(true);
    }

    /// <inheritdoc />
    public async Task<RandevuDto?> DetayGetirAsync(
        int randevuId,
        string kullaniciId,
        bool adminMi = false,
        int? veterinerId = null,
        CancellationToken cancellationToken = default)
    {
        var randevu = await DetayliSorgu()
            .FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);

        if (randevu is null)
        {
            return null;
        }

        var erisebilir = adminMi
                         || (veterinerId.HasValue && randevu.VeterinerId == veterinerId.Value)
                         || (!string.IsNullOrWhiteSpace(kullaniciId) && randevu.EvcilHayvan.SahipId == kullaniciId);

        return erisebilir ? DtoyaCevir(randevu) : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RandevuDto>> UyeninRandevulariAsync(
        string kullaniciId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
        {
            return [];
        }

        var kayitlar = await DetayliSorgu()
            .Where(r => r.EvcilHayvan.SahipId == kullaniciId)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync(cancellationToken);

        return kayitlar.Select(DtoyaCevir).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RandevuDto>> VeterinerinRandevulariAsync(
        int veterinerId,
        CancellationToken cancellationToken = default)
    {
        var kayitlar = await DetayliSorgu()
            .Where(r => r.VeterinerId == veterinerId)
            .OrderBy(r => r.Baslangic)
            .ToListAsync(cancellationToken);

        return kayitlar.Select(DtoyaCevir).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RandevuDto>> AdminListeleAsync(
        RandevuFiltreIstegi? filtre = null,
        CancellationToken cancellationToken = default)
    {
        var sorgu = DetayliSorgu();

        if (filtre is not null)
        {
            if (filtre.Durum.HasValue)
            {
                sorgu = sorgu.Where(r => r.Durum == filtre.Durum.Value);
            }

            if (filtre.BaslangicTarihi.HasValue)
            {
                var baslangic = filtre.BaslangicTarihi.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.Baslangic >= baslangic);
            }

            if (filtre.BitisTarihi.HasValue)
            {
                var bitis = filtre.BitisTarihi.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.Baslangic < bitis);
            }

            if (filtre.VeterinerId.HasValue)
            {
                sorgu = sorgu.Where(r => r.VeterinerId == filtre.VeterinerId.Value);
            }
        }

        var kayitlar = await sorgu
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync(cancellationToken);

        return kayitlar.Select(DtoyaCevir).ToList();
    }

    private async Task<Sonuc<(Hizmet Hizmet, Veteriner Veteriner, DateTime Bitis)>> RandevuKurallariniDogrulaAsync(
        EvcilHayvan hayvan,
        int hizmetId,
        int veterinerId,
        DateTime baslangic,
        DateTime referansSimdi,
        int? haricRandevuId,
        CancellationToken cancellationToken)
    {
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId, cancellationToken);

        if (hizmet is null || !hizmet.Aktif)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz("Seçilen hizmet bulunamadı veya şu anda aktif değil.");
        }

        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId, cancellationToken);

        if (veteriner is null || !veteriner.Aktif)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz("Seçilen veteriner hekim bulunamadı veya aktif değil.");
        }

        if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz($"{veteriner.AdSoyad} seçilen hizmeti ({hizmet.Ad}) vermemektedir.");
        }

        if (baslangic.Second != 0
            || baslangic.Millisecond != 0
            || baslangic.Microsecond != 0
            || baslangic.Minute % MusaitlikService.SlotAdimDakika != 0)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                "Randevu başlangıç saati 15 dakikalık dilimlerde olmalıdır (ör. 09:00, 09:15, 09:30, 09:45).");
        }

        if (baslangic <= referansSimdi)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz("Geçmiş bir tarih veya saate randevu oluşturulamaz.");
        }

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz("Randevu aynı gün içinde tamamlanmalıdır.");
        }

        var calismaSaati = await _db.CalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Gun == baslangic.DayOfWeek, cancellationToken);

        if (calismaSaati is null || calismaSaati.KapaliMi)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                $"Klinik {CalismaSaatiService.GunTurkceAdi(baslangic.DayOfWeek)} günleri kapalıdır.");
        }

        var baslangicSaat = TimeOnly.FromDateTime(baslangic);
        var bitisSaat = TimeOnly.FromDateTime(bitis);

        if (baslangicSaat < calismaSaati.Acilis || bitisSaat > calismaSaati.Kapanis)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                $"Seçilen saat klinik çalışma saatleri ({calismaSaati.Acilis:HH:mm}–{calismaSaati.Kapanis:HH:mm}) dışındadır.");
        }

        var gununMusaitlikleri = veteriner.Musaitlikler
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .Select(m => (m.Baslangic, m.Bitis))
            .ToList();

        var birlesikAraliklar = MusaitlikService.BitisikAraliklariBirlestir(gununMusaitlikleri);
        var basDk = MusaitlikService.DakikayaCevir(baslangicSaat);
        var bitDk = MusaitlikService.DakikayaCevir(bitisSaat);

        var musaitlikIcindeMi = birlesikAraliklar.Any(a => basDk >= a.BaslangicDakika && bitDk <= a.BitisDakika);
        if (!musaitlikIcindeMi)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                $"{veteriner.AdSoyad} seçilen gün ve saat aralığında müsait değildir.");
        }

        // Aynı hekimin Bekliyor veya Onaylandi randevularıyla çakışma kontrolü: [Baslangic, Bitis)
        var hekimCakisan = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veteriner.Id
                        && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.Baslangic < bitis
                        && r.Bitis > baslangic)
            .OrderBy(r => r.Baslangic)
            .Select(r => new { r.Baslangic, r.Bitis })
            .FirstOrDefaultAsync(cancellationToken);

        if (hekimCakisan is not null)
        {
            var enYakinSaat = await _musaitlikService.EnYakinBosSaatBulAsync(
                veteriner.Id,
                hizmet.Id,
                baslangic,
                referansSimdi,
                haricRandevuId,
                cancellationToken);

            var oneriMetni = enYakinSaat is not null
                ? $"En yakın boş saat: {enYakinSaat}"
                : "Bu gün için başka uygun saat bulunmuyor.";

            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                $"{veteriner.AdSoyad} {hekimCakisan.Baslangic:HH:mm}–{hekimCakisan.Bitis:HH:mm} arasında dolu. {oneriMetni}");
        }

        // Aynı hayvanın aynı saatte başka bir Bekliyor veya Onaylandi randevusu olamaz.
        var hayvanCakisan = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == hayvan.Id
                        && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.Baslangic < bitis
                        && r.Bitis > baslangic)
            .OrderBy(r => r.Baslangic)
            .Select(r => new { r.Baslangic, r.Bitis })
            .FirstOrDefaultAsync(cancellationToken);

        if (hayvanCakisan is not null)
        {
            return Sonuc<(Hizmet, Veteriner, DateTime)>.Basarisiz(
                $"{hayvan.Ad} için {hayvanCakisan.Baslangic:HH:mm}–{hayvanCakisan.Bitis:HH:mm} arasında zaten başka bir randevu bulunmaktadır.");
        }

        return Sonuc<(Hizmet, Veteriner, DateTime)>.Basari((hizmet, veteriner, bitis));
    }

    private static bool YonetimYetkisiVarMi(Randevu randevu, bool adminMi, int? veterinerId)
    {
        return adminMi || (veterinerId.HasValue && randevu.VeterinerId == veterinerId.Value);
    }

    private IQueryable<Randevu> DetayliSorgu()
    {
        return _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu);
    }

    private Task<Randevu?> RandevuyuDetaylaGetirAsync(int randevuId, CancellationToken cancellationToken)
    {
        return _db.Randevular
            .Include(r => r.EvcilHayvan)
                .ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == randevuId, cancellationToken);
    }

    private static RandevuDto DtoyaCevir(Randevu r)
    {
        MuayeneNotuDto? notDto = r.MuayeneNotu is null
            ? null
            : new MuayeneNotuDto(
                r.MuayeneNotu.Id,
                r.MuayeneNotu.Tani,
                r.MuayeneNotu.Tedavi,
                r.MuayeneNotu.Notlar,
                r.MuayeneNotu.Tarih);

        return new RandevuDto(
            r.Id,
            r.EvcilHayvanId,
            r.EvcilHayvan.Ad,
            r.EvcilHayvan.Tur,
            r.EvcilHayvan.SahipId,
            r.EvcilHayvan.Sahip.AdSoyad,
            r.VeterinerId,
            r.Veteriner.AdSoyad,
            r.Veteriner.Unvan,
            r.HizmetId,
            r.Hizmet.Ad,
            r.Baslangic,
            r.Bitis,
            r.SureDakika,
            r.Ucret,
            r.Durum,
            DurumTurkceAdi(r.Durum),
            r.RedNedeni,
            r.SahipNotu,
            r.OlusturmaTarihi,
            notDto);
    }
}
