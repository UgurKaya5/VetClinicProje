using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models.Entities;
using VetKlinik.Web.Services;

namespace VetKlinik.Tests;

public class RandevuServisTests
{
    private sealed record TestOrtam(
        SqliteConnection Connection,
        AppDbContext Db,
        IMusaitlikService MusaitlikService,
        IRandevuService RandevuService,
        int Vet1Id,
        int Vet2Id,
        int MuayeneHizmetId,
        int DisHizmetId,
        int HayvanAId,
        int HayvanBId);

    // Sabit referans zamanı: 2026-12-14 Pazartesi 08:00 (testlerin takvim gününden bağımsız geçmesi için)
    private static readonly DateTime ReferansSimdi = new(2026, 12, 14, 8, 0, 0);
    private static readonly DateOnly TestPazartesi = new(2026, 12, 14);
    private static readonly DateOnly TestSali = new(2026, 12, 15);
    private static readonly DateOnly TestPazar = new(2026, 12, 20);

    private static async Task<TestOrtam> OrtamOlusturAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db);

        db.Users.AddRange(
            new AppUser { Id = "uye-a", UserName = "a@test.com", Email = "a@test.com", AdSoyad = "Üye A" },
            new AppUser { Id = "uye-b", UserName = "b@test.com", Email = "b@test.com", AdSoyad = "Üye B" },
            new AppUser { Id = "admin-1", UserName = "admin@test.com", Email = "admin@test.com", AdSoyad = "Admin" }
        );

        var muayene = await db.Hizmetler.FirstAsync(h => h.Ad == "Genel Muayene"); // 30 dk, 650 TL
        var disTemizligi = await db.Hizmetler.FirstAsync(h => h.Ad == "Diş Temizliği"); // 60 dk, 1400 TL

        var vet1 = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Kaya",
            Unvan = "Veteriner Hekim",
            Aktif = true,
            Hizmetler = [muayene],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(12, 0) },
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(13, 0), Bitis = new TimeOnly(17, 0) },
                new Musaitlik { Gun = DayOfWeek.Tuesday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var vet2 = new Veteriner
        {
            AdSoyad = "Dr. Mehmet Demir",
            Unvan = "Uzman Veteriner Hekim",
            Aktif = true,
            Hizmetler = [muayene, disTemizligi],
            Musaitlikler =
            [
                new Musaitlik { Gun = DayOfWeek.Monday, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) }
            ]
        };

        var hayvanA = new EvcilHayvan
        {
            SahipId = "uye-a",
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 5, 1),
            Kilo = 4.2m
        };

        var hayvanB = new EvcilHayvan
        {
            SahipId = "uye-b",
            Ad = "Karabaş",
            Tur = "Köpek",
            Irk = "Golden",
            DogumTarihi = new DateOnly(2022, 3, 10),
            Kilo = 24.5m
        };

        db.Veterinerler.AddRange(vet1, vet2);
        db.EvcilHayvanlar.AddRange(hayvanA, hayvanB);
        await db.SaveChangesAsync();

        var musaitlikService = new MusaitlikService(db);
        var randevuService = new RandevuService(db, musaitlikService);

        return new TestOrtam(
            connection,
            db,
            musaitlikService,
            randevuService,
            vet1.Id,
            vet2.Id,
            muayene.Id,
            disTemizligi.Id,
            hayvanA.Id,
            hayvanB.Id);
    }

    [Fact]
    public async Task MusaitlikService_UygunSaatler_15DkAdimlaHesaplarVeKapaliGecmisDoluSaatleriEler()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // 10:00–10:30 arasında mevcut bir Bekliyor randevusu ekle
        var ekle = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(ekle.Basarili);

        // Referans saat 09:10 iken: 09:00 geçmiş olmalı, 09:45 (09:45-10:15) ve 10:00-10:15 çakıştığı için elenmeli,
        // 10:30 (bitişik) ve 11:30 (11:30-12:00) müsait olmalı, 11:45 (11:45-12:15) 12:00 sınırını aştığı için olmamalı.
        var sonuc = await ortam.MusaitlikService.UygunSaatlerAsync(
            ortam.MuayeneHizmetId,
            TestPazartesi,
            ortam.Vet1Id,
            simdi: new DateTime(2026, 12, 14, 9, 10, 0));

        Assert.True(sonuc.Basarili);
        Assert.False(sonuc.Veri!.KlinikKapaliMi);
        var vet1Slotlari = Assert.Single(sonuc.Veri.Hekimler).Saatler;

        Assert.DoesNotContain("09:00", vet1Slotlari);
        Assert.Contains("09:15", vet1Slotlari);
        Assert.DoesNotContain("09:45", vet1Slotlari);
        Assert.DoesNotContain("10:00", vet1Slotlari);
        Assert.DoesNotContain("10:15", vet1Slotlari);
        Assert.Contains("10:30", vet1Slotlari);
        Assert.Contains("11:30", vet1Slotlari);
        Assert.DoesNotContain("11:45", vet1Slotlari);
        Assert.Contains("13:00", vet1Slotlari);

        // Pazar günü kapalı
        var pazarSonuc = await ortam.MusaitlikService.UygunSaatlerAsync(ortam.MuayeneHizmetId, TestPazar, simdi: ReferansSimdi);
        Assert.True(pazarSonuc.Basarili);
        Assert.True(pazarSonuc.Veri!.KlinikKapaliMi);
        Assert.Empty(pazarSonuc.Veri.Hekimler);

        // Geçmiş tarih boş döner
        var gecmisSonuc = await ortam.MusaitlikService.UygunSaatlerAsync(ortam.MuayeneHizmetId, TestPazartesi.AddDays(-1), simdi: ReferansSimdi);
        Assert.True(gecmisSonuc.Basarili);
        Assert.Empty(gecmisSonuc.Veri!.Hekimler);
    }

    [Fact]
    public async Task RandevuOlustur_Basarili_BekliyorDurumundaVeHizmetSureUcretiKopyalanir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        var baslangic = new DateTime(2026, 12, 14, 14, 0, 0);
        var sonuc = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, baslangic, "Hafif öksürük var"),
            "uye-a",
            ReferansSimdi);

        Assert.True(sonuc.Basarili);
        var dto = sonuc.Veri!;
        Assert.Equal(RandevuDurumu.Bekliyor, dto.Durum);
        Assert.Equal(30, dto.SureDakika);
        Assert.Equal(650m, dto.Ucret);
        Assert.Equal(baslangic.AddMinutes(30), dto.Bitis);
        Assert.Equal("Hafif öksürük var", dto.SahipNotu);

        // Hizmet ücreti sonradan değişse bile randevuya kopyalanan ücret sabit kalmalı
        var hizmet = await db.Hizmetler.FirstAsync(h => h.Id == ortam.MuayeneHizmetId);
        hizmet.Ucret = 999m;
        await db.SaveChangesAsync();

        var tekrarOku = await ortam.RandevuService.DetayGetirAsync(dto.Id, "uye-a");
        Assert.NotNull(tekrarOku);
        Assert.Equal(650m, tekrarOku!.Ucret);
    }

    [Fact]
    public async Task RandevuOlustur_TamVeKismiCakisma_ReddedilirVeEnYakinBosSaatOnerilir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // 14:00–14:30 arasına ilk randevuyu al
        var ilk = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 14, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(ilk.Basarili);

        // Tam çakışma: 14:00
        var tam = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 14, 0, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.False(tam.Basarili);
        Assert.Contains("Dr. Ayşe Kaya 14:00–14:30 arasında dolu", tam.Hata);
        Assert.Contains("En yakın boş saat: 14:30", tam.Hata);

        // Kısmi çakışma (sonradan taşan): 14:15–14:45
        var kismiSonra = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 14, 15, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.False(kismiSonra.Basarili);
        Assert.Contains("14:00–14:30", kismiSonra.Hata);
        Assert.Contains("14:30", kismiSonra.Hata);

        // Kısmi çakışma (önceden taşan): 13:45–14:15
        var kismiOnce = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 13, 45, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.False(kismiOnce.Basarili);
        Assert.Contains("14:00–14:30", kismiOnce.Hata);
    }

    [Fact]
    public async Task RandevuOlustur_ArtArdaBitisikRandevu_CakismaDegildir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        var ilk = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 14, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(ilk.Basarili);

        // Tam bitiş anında başlayan bitişik randevu (14:30–15:00)
        var sonra = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 14, 30, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.True(sonra.Basarili);

        // Tam başlangıç anında biten önceki bitişik randevu (13:30–14:00)
        var once = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 13, 30, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.True(once.Basarili);
    }

    [Fact]
    public async Task RandevuOlustur_MusaitlikDisiKapaliGunGecmisTarihVeAdimDisi_Reddedilir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // Hekim öğle arası (12:00–13:00) müsaitlik dışı
        var ogleArasi = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 12, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(ogleArasi.Basarili);
        Assert.Contains("müsait değildir", ogleArasi.Hata);

        // Bitişi müsaitlik dışına taşan (11:45–12:15)
        var tasan = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 11, 45, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(tasan.Basarili);

        // Kapalı gün (Pazar)
        var kapaliGun = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 20, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(kapaliGun.Basarili);
        Assert.Contains("kapalıdır", kapaliGun.Hata);

        // Geçmiş saat (ReferansSimdi 08:00 iken 07:45 ve tam 08:00)
        var gecmis = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 7, 45, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(gecmis.Basarili);
        Assert.Contains("Geçmiş", gecmis.Hata);

        // 15 dakika adımı dışı (10:05)
        var adimDisi = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 5, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(adimDisi.Basarili);
        Assert.Contains("15 dakikalık", adimDisi.Hata);
    }

    [Fact]
    public async Task RandevuOlustur_HekimHizmetiVermiyorsaVeyaPasifse_Reddedilir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // Vet1 Diş Temizliği hizmetini vermiyor
        var vermedigiHizmet = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.DisHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(vermedigiHizmet.Basarili);
        Assert.Contains("vermemektedir", vermedigiHizmet.Hata);

        // Hizmet pasif yapılınca randevu alınamaz
        var muayene = await db.Hizmetler.FirstAsync(h => h.Id == ortam.MuayeneHizmetId);
        muayene.Aktif = false;
        await db.SaveChangesAsync();

        var pasifHizmet = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(pasifHizmet.Basarili);
        Assert.Contains("aktif değil", pasifHizmet.Hata);
    }

    [Fact]
    public async Task RandevuOlustur_ReddedilmisVeyaIptalEdilmisRandevu_CakismaSayilmaz()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // 10:00 randevusunu oluştur ve reddet
        var ilk = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(ilk.Basarili);

        var red = await ortam.RandevuService.ReddetAsync(ilk.Veri!.Id, "Acil ameliyat nedeniyle uygun değil.", adminMi: false, veterinerId: ortam.Vet1Id);
        Assert.True(red.Basarili);
        Assert.Equal(RandevuDurumu.Reddedildi, red.Veri!.Durum);

        // Aynı 10:00 saatine yeni randevu alınabilmeli
        var yeniAyniSaat = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.True(yeniAyniSaat.Basarili);

        // Şimdi üye bunu iptal etsin
        var iptal = await ortam.RandevuService.IptalEtAsync(yeniAyniSaat.Veri!.Id, "uye-b", ReferansSimdi);
        Assert.True(iptal.Basarili);
        Assert.Equal(RandevuDurumu.IptalEdildi, iptal.Veri!.Durum);

        // İptal sonrası tekrar 10:00 alınabilmeli
        var tekrar = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(tekrar.Basarili);
    }

    [Fact]
    public async Task RandevuOlustur_AyniHayvanAyniSaatteIkiRandevuVeBaskasininHayvani_Reddedilir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        // Pamuk (uye-a) için Vet1 ile 10:00–10:30 randevusu
        var ilk = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.True(ilk.Basarili);

        // Aynı hayvan (Pamuk) için Vet2 ile çakışan 10:15–10:45 randevusu alınamaz
        var ayniHayvanCakisma = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet2Id, new DateTime(2026, 12, 14, 10, 15, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(ayniHayvanCakisma.Basarili);
        Assert.Contains("Pamuk", ayniHayvanCakisma.Hata);

        // uye-a, uye-b'nin hayvanına (Karabaş) randevu alamaz
        var baskasininHayvani = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet2Id, new DateTime(2026, 12, 14, 11, 0, 0)),
            "uye-a",
            ReferansSimdi);
        Assert.False(baskasininHayvani.Basarili);
        Assert.Contains("size ait değil", baskasininHayvani.Hata);
    }

    [Fact]
    public async Task DurumGecisleri_OnaylaReddetIptalEtTamamlaVeYetkiKurallariCalisir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        var baslangic = new DateTime(2026, 12, 14, 10, 0, 0);
        var olustur = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, baslangic),
            "uye-a",
            ReferansSimdi);
        Assert.True(olustur.Basarili);
        var randevuId = olustur.Veri!.Id;

        // Vet2, Vet1'in randevusunu onaylayamaz veya reddedemez
        var yetkisizOnay = await ortam.RandevuService.OnaylaAsync(randevuId, adminMi: false, veterinerId: ortam.Vet2Id);
        Assert.False(yetkisizOnay.Basarili);

        var bosRedNedeni = await ortam.RandevuService.ReddetAsync(randevuId, "   ", adminMi: false, veterinerId: ortam.Vet1Id);
        Assert.False(bosRedNedeni.Basarili);

        // Bekliyor durumundaki randevu doğrudan tamamlanamaz
        var beklemedeTamamla = await ortam.RandevuService.TamamlaAsync(
            randevuId,
            new MuayeneNotuIstegi("Sağlıklı", "Kontrol tamamlandı"),
            adminMi: false,
            veterinerId: ortam.Vet1Id,
            simdi: baslangic.AddMinutes(30));
        Assert.False(beklemedeTamamla.Basarili);

        // Vet1 kendi randevusunu onaylar
        var onay = await ortam.RandevuService.OnaylaAsync(randevuId, adminMi: false, veterinerId: ortam.Vet1Id);
        Assert.True(onay.Basarili);
        Assert.Equal(RandevuDurumu.Onaylandi, onay.Veri!.Durum);

        // Başlangıç saati gelmeden tamamlanamaz
        var erkenTamamla = await ortam.RandevuService.TamamlaAsync(
            randevuId,
            new MuayeneNotuIstegi("Sağlıklı", "Kontrol tamamlandı"),
            adminMi: false,
            veterinerId: ortam.Vet1Id,
            simdi: baslangic.AddMinutes(-15));
        Assert.False(erkenTamamla.Basarili);

        // Başlangıç saati geçmiş randevuyu üye iptal edemez; başka üye hiç iptal edemez
        var baskasiIptal = await ortam.RandevuService.IptalEtAsync(randevuId, "uye-b", ReferansSimdi);
        Assert.False(baskasiIptal.Basarili);

        var gecmisIptal = await ortam.RandevuService.IptalEtAsync(randevuId, "uye-a", simdi: baslangic.AddMinutes(5));
        Assert.False(gecmisIptal.Basarili);

        // Başlangıç saati geldikten sonra Vet1 muayene notuyla tamamlar
        var tamamla = await ortam.RandevuService.TamamlaAsync(
            randevuId,
            new MuayeneNotuIstegi("Üst solunum yolu enfeksiyonu", "5 gün antibiyotik", "1 hafta sonra kontrol"),
            adminMi: false,
            veterinerId: ortam.Vet1Id,
            simdi: baslangic.AddMinutes(25));
        Assert.True(tamamla.Basarili);
        Assert.Equal(RandevuDurumu.Tamamlandi, tamamla.Veri!.Durum);
        Assert.NotNull(tamamla.Veri.MuayeneNotu);
        Assert.Equal("Üst solunum yolu enfeksiyonu", tamamla.Veri.MuayeneNotu!.Tani);
        Assert.Equal("5 gün antibiyotik", tamamla.Veri.MuayeneNotu.Tedavi);
    }

    [Fact]
    public async Task AdminGuncelleVeDetaySahiplikKontrolu_CakismaVeErisimKurallariCalisir()
    {
        var ortam = await OrtamOlusturAsync();
        await using var connection = ortam.Connection;
        await using var db = ortam.Db;

        var r1 = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanAId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 10, 0, 0)),
            "uye-a",
            ReferansSimdi);
        var r2 = await ortam.RandevuService.OlusturAsync(
            new RandevuOlusturIstegi(ortam.HayvanBId, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 11, 0, 0)),
            "uye-b",
            ReferansSimdi);
        Assert.True(r1.Basarili && r2.Basarili);

        // Admin r1'i r2 ile çakışan 11:00'a taşıyamaz
        var cakisanGuncelle = await ortam.RandevuService.GuncelleAsync(
            new RandevuGuncelleIstegi(r1.Veri!.Id, ortam.MuayeneHizmetId, ortam.Vet1Id, new DateTime(2026, 12, 14, 11, 0, 0)),
            ReferansSimdi);
        Assert.False(cakisanGuncelle.Basarili);

        // Admin r1'i kendi saatinde Vet2 + Diş Temizliği (60 dk, 1400 TL) olarak güncelleyebilir
        var guncel = await ortam.RandevuService.GuncelleAsync(
            new RandevuGuncelleIstegi(r1.Veri.Id, ortam.DisHizmetId, ortam.Vet2Id, new DateTime(2026, 12, 14, 10, 15, 0), "Admin taşıdı"),
            ReferansSimdi);
        Assert.True(guncel.Basarili);
        Assert.Equal(60, guncel.Veri!.SureDakika);
        Assert.Equal(1400m, guncel.Veri.Ucret);
        Assert.Equal(ortam.Vet2Id, guncel.Veri.VeterinerId);

        // Detay erişimi: uye-a, Vet2 ve Admin görebilir; uye-b ve Vet1 (artık Vet2'nin randevusu) göremez
        Assert.NotNull(await ortam.RandevuService.DetayGetirAsync(r1.Veri.Id, "uye-a"));
        Assert.NotNull(await ortam.RandevuService.DetayGetirAsync(r1.Veri.Id, "vet2-user", veterinerId: ortam.Vet2Id));
        Assert.NotNull(await ortam.RandevuService.DetayGetirAsync(r1.Veri.Id, "admin-1", adminMi: true));
        Assert.Null(await ortam.RandevuService.DetayGetirAsync(r1.Veri.Id, "uye-b"));
        Assert.Null(await ortam.RandevuService.DetayGetirAsync(r1.Veri.Id, "vet1-user", veterinerId: ortam.Vet1Id));

        // Admin filtreli listeleme ve silme
        var vet2Listesi = await ortam.RandevuService.AdminListeleAsync(new RandevuFiltreIstegi(VeterinerId: ortam.Vet2Id));
        Assert.Single(vet2Listesi);

        var sil = await ortam.RandevuService.SilAsync(r2.Veri!.Id);
        Assert.True(sil.Basarili);
        Assert.Null(await ortam.RandevuService.DetayGetirAsync(r2.Veri.Id, "admin-1", adminMi: true));
    }
}
