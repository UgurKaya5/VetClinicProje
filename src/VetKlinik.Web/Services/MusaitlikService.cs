using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Services;

/// <summary>
/// Klinik çalışma saatleri, hekim müsaitlikleri ve mevcut randevulara göre uygun randevu slotlarını hesaplar.
/// </summary>
public class MusaitlikService : IMusaitlikService
{
    /// <summary>
    /// Randevu başlangıç saatlerinin adım aralığı (dakika).
    /// </summary>
    public const int SlotAdimDakika = 15;

    private readonly AppDbContext _db;

    public MusaitlikService(AppDbContext db)
    {
        _db = db;
    }

    /// <inheritdoc />
    public async Task<Sonuc<GunlukMusaitlikDto>> UygunSaatlerAsync(
        int hizmetId,
        DateOnly tarih,
        int? veterinerId = null,
        DateTime? simdi = null,
        CancellationToken cancellationToken = default)
    {
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId, cancellationToken);

        if (hizmet is null || !hizmet.Aktif)
        {
            return Sonuc<GunlukMusaitlikDto>.Basarisiz("Seçilen hizmet bulunamadı veya şu anda aktif değil.");
        }

        var referansSimdi = simdi ?? DateTime.Now;
        var bugun = DateOnly.FromDateTime(referansSimdi);

        var calismaSaati = await _db.CalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Gun == tarih.DayOfWeek, cancellationToken);

        if (calismaSaati is null || calismaSaati.KapaliMi)
        {
            return Sonuc<GunlukMusaitlikDto>.Basari(new GunlukMusaitlikDto(
                hizmet.Id,
                hizmet.Ad,
                hizmet.SureDakika,
                hizmet.Ucret,
                tarih,
                KlinikKapaliMi: true,
                Hekimler: []));
        }

        if (tarih < bugun)
        {
            return Sonuc<GunlukMusaitlikDto>.Basari(new GunlukMusaitlikDto(
                hizmet.Id,
                hizmet.Ad,
                hizmet.SureDakika,
                hizmet.Ucret,
                tarih,
                KlinikKapaliMi: false,
                Hekimler: []));
        }

        var hekimSorgusu = _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.Aktif && v.Hizmetler.Any(h => h.Id == hizmetId));

        if (veterinerId.HasValue)
        {
            hekimSorgusu = hekimSorgusu.Where(v => v.Id == veterinerId.Value);
        }

        var hekimler = await hekimSorgusu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.Unvan,
                Musaitlikler = v.Musaitlikler
                    .Where(m => m.Gun == tarih.DayOfWeek)
                    .Select(m => new { m.Baslangic, m.Bitis })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        if (hekimler.Count == 0)
        {
            return Sonuc<GunlukMusaitlikDto>.Basari(new GunlukMusaitlikDto(
                hizmet.Id,
                hizmet.Ad,
                hizmet.SureDakika,
                hizmet.Ucret,
                tarih,
                KlinikKapaliMi: false,
                Hekimler: []));
        }

        var hekimIdleri = hekimler.Select(h => h.Id).ToList();
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var doluRandevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => hekimIdleri.Contains(r.VeterinerId)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.Baslangic < gunBitis
                        && r.Bitis > gunBaslangic)
            .Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis })
            .ToListAsync(cancellationToken);

        var randevuGruplari = doluRandevular
            .GroupBy(r => r.VeterinerId)
            .ToDictionary(g => g.Key, g => g.Select(x => (x.Baslangic, x.Bitis)).ToList());

        var sonucHekimler = new List<HekimUygunSaatleriDto>();

        foreach (var hekim in hekimler)
        {
            if (hekim.Musaitlikler.Count == 0)
            {
                continue;
            }

            var araliklar = hekim.Musaitlikler
                .Select(m => (m.Baslangic, m.Bitis))
                .ToList();

            var dolu = randevuGruplari.TryGetValue(hekim.Id, out var liste)
                ? liste
                : [];

            var saatler = SlotlariHesapla(
                tarih,
                calismaSaati.Acilis,
                calismaSaati.Kapanis,
                araliklar,
                dolu,
                hizmet.SureDakika,
                referansSimdi);

            if (saatler.Count > 0)
            {
                sonucHekimler.Add(new HekimUygunSaatleriDto(
                    hekim.Id,
                    hekim.AdSoyad,
                    hekim.Unvan,
                    saatler));
            }
        }

        return Sonuc<GunlukMusaitlikDto>.Basari(new GunlukMusaitlikDto(
            hizmet.Id,
            hizmet.Ad,
            hizmet.SureDakika,
            hizmet.Ucret,
            tarih,
            KlinikKapaliMi: false,
            Hekimler: sonucHekimler));
    }

    /// <inheritdoc />
    public async Task<string?> EnYakinBosSaatBulAsync(
        int veterinerId,
        int hizmetId,
        DateTime hedefBaslangic,
        DateTime? simdi = null,
        int? haricRandevuId = null,
        CancellationToken cancellationToken = default)
    {
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.Aktif, cancellationToken);

        if (hizmet is null)
        {
            return null;
        }

        var tarih = DateOnly.FromDateTime(hedefBaslangic);
        var referansSimdi = simdi ?? DateTime.Now;

        var calismaSaati = await _db.CalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Gun == tarih.DayOfWeek, cancellationToken);

        if (calismaSaati is null || calismaSaati.KapaliMi)
        {
            return null;
        }

        var musaitlikler = await _db.Musaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == tarih.DayOfWeek)
            .Select(m => new { m.Baslangic, m.Bitis })
            .ToListAsync(cancellationToken);

        if (musaitlikler.Count == 0)
        {
            return null;
        }

        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var doluRandevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId
                        && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value)
                        && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi)
                        && r.Baslangic < gunBitis
                        && r.Bitis > gunBaslangic)
            .Select(r => new { r.Baslangic, r.Bitis })
            .ToListAsync(cancellationToken);

        var saatler = SlotlariHesapla(
            tarih,
            calismaSaati.Acilis,
            calismaSaati.Kapanis,
            musaitlikler.Select(m => (m.Baslangic, m.Bitis)).ToList(),
            doluRandevular.Select(r => (r.Baslangic, r.Bitis)).ToList(),
            hizmet.SureDakika,
            referansSimdi);

        if (saatler.Count == 0)
        {
            return null;
        }

        var hedefSaat = TimeOnly.FromDateTime(hedefBaslangic);

        // Önce istenen saatten sonraki en yakın boş saati, yoksa aynı gün içindeki en yakın önceki boş saati öner.
        var sonraki = saatler
            .Select(TimeOnly.Parse)
            .Where(s => s >= hedefSaat)
            .OrderBy(s => s)
            .Cast<TimeOnly?>()
            .FirstOrDefault();

        if (sonraki.HasValue)
        {
            return sonraki.Value.ToString("HH:mm");
        }

        var onceki = saatler
            .Select(TimeOnly.Parse)
            .OrderByDescending(s => s)
            .First();

        return onceki.ToString("HH:mm");
    }

    /// <summary>
    /// Bitişik veya kesişen saat aralıklarını tek birleşik aralıklar listesine dönüştürür.
    /// </summary>
    internal static List<(int BaslangicDakika, int BitisDakika)> BitisikAraliklariBirlestir(
        IEnumerable<(TimeOnly Baslangic, TimeOnly Bitis)> araliklar)
    {
        var sirali = araliklar
            .Select(a => (BaslangicDakika: DakikayaCevir(a.Baslangic), BitisDakika: DakikayaCevir(a.Bitis)))
            .Where(a => a.BitisDakika > a.BaslangicDakika)
            .OrderBy(a => a.BaslangicDakika)
            .ThenBy(a => a.BitisDakika)
            .ToList();

        var birlesik = new List<(int BaslangicDakika, int BitisDakika)>();
        foreach (var aralik in sirali)
        {
            if (birlesik.Count == 0 || aralik.BaslangicDakika > birlesik[^1].BitisDakika)
            {
                birlesik.Add(aralik);
            }
            else if (aralik.BitisDakika > birlesik[^1].BitisDakika)
            {
                birlesik[^1] = (birlesik[^1].BaslangicDakika, aralik.BitisDakika);
            }
        }

        return birlesik;
    }

    private static List<string> SlotlariHesapla(
        DateOnly tarih,
        TimeOnly klinikAcilis,
        TimeOnly klinikKapanis,
        IReadOnlyList<(TimeOnly Baslangic, TimeOnly Bitis)> musaitlikler,
        IReadOnlyList<(DateTime Baslangic, DateTime Bitis)> doluRandevular,
        int sureDakika,
        DateTime referansSimdi)
    {
        var klinikAcilisDk = DakikayaCevir(klinikAcilis);
        var klinikKapanisDk = DakikayaCevir(klinikKapanis);
        var birlesikMusaitlikler = BitisikAraliklariBirlestir(musaitlikler);

        var saatler = new List<string>();

        foreach (var (basDk, bitDk) in birlesikMusaitlikler)
        {
            var etkiliBas = Math.Max(basDk, klinikAcilisDk);
            var etkiliBit = Math.Min(bitDk, klinikKapanisDk);

            if (etkiliBit - etkiliBas < sureDakika)
            {
                continue;
            }

            // Başlangıcı 15 dakikalık adıma yukarı yuvarla.
            var mod = etkiliBas % SlotAdimDakika;
            if (mod != 0)
            {
                etkiliBas += SlotAdimDakika - mod;
            }

            for (var adayBas = etkiliBas; adayBas + sureDakika <= etkiliBit; adayBas += SlotAdimDakika)
            {
                var slotBaslangic = tarih.ToDateTime(TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(adayBas)));
                if (slotBaslangic <= referansSimdi)
                {
                    continue;
                }

                var slotBitis = slotBaslangic.AddMinutes(sureDakika);
                var cakisiyorMu = doluRandevular.Any(r => slotBaslangic < r.Bitis && slotBitis > r.Baslangic);
                if (!cakisiyorMu)
                {
                    saatler.Add(TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(adayBas)).ToString("HH:mm"));
                }
            }
        }

        return saatler;
    }

    internal static int DakikayaCevir(TimeOnly saat) => saat.Hour * 60 + saat.Minute;
}
