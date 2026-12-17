using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Data;

/// <summary>
/// Uygulama açılışında temel klinik verilerini ve Identity rollerini/admin hesabını idempotent olarak ekler.
/// </summary>
public static class SeedData
{
    public const string VarsayilanAdminEposta = "b201210073@sakarya.edu.tr";
    public const string VarsayilanAdminSifre = "sau";

    /// <summary>
    /// Veritabanında eksik olan başlangıç klinik kayıtlarını oluşturur.
    /// </summary>
    public static async Task InitializeAsync(AppDbContext context)
    {
        await SeedCalismaSaatleriAsync(context);
        await SeedHizmetlerAsync(context);
        await SeedUzmanlikAlanlariAsync(context);
    }

    /// <summary>
    /// Admin, Veteriner ve Uye rollerini ve varsayılan Admin kullanıcısını oluşturur.
    /// </summary>
    public static async Task SeedIdentityAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<AppUser> userManager,
        IConfiguration? configuration = null)
    {
        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var adminEposta = configuration?["AdminSeed:Email"] ?? VarsayilanAdminEposta;
        var adminSifre = configuration?["AdminSeed:Password"] ?? VarsayilanAdminSifre;

        var admin = await userManager.FindByEmailAsync(adminEposta);
        if (admin is null)
        {
            admin = new AppUser
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Uğur Kaya",
                Telefon = "0264 555 01 42",
                PhoneNumber = "0264 555 01 42",
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(admin, adminSifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin kullanıcısı oluşturulamadı: {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }

    private static async Task SeedCalismaSaatleriAsync(AppDbContext context)
    {
        if (await context.CalismaSaatleri.AnyAsync())
        {
            return;
        }

        var gunler = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday,
            DayOfWeek.Saturday,
            DayOfWeek.Sunday
        };

        var saatler = gunler.Select(gun => new CalismaSaati
        {
            Gun = gun,
            Acilis = gun == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(9, 0),
            Kapanis = gun == DayOfWeek.Sunday ? new TimeOnly(0, 0) : new TimeOnly(18, 0),
            KapaliMi = gun == DayOfWeek.Sunday
        });

        await context.CalismaSaatleri.AddRangeAsync(saatler);
        await context.SaveChangesAsync();
    }

    private static async Task SeedHizmetlerAsync(AppDbContext context)
    {
        if (await context.Hizmetler.AnyAsync())
        {
            return;
        }

        var hizmetler = new[]
        {
            new Hizmet
            {
                Ad = "Genel Muayene",
                Aciklama = "Kapsamlı fiziksel kontrol, ateş-nabız değerlendirmesi ve rutin sağlık taraması.",
                SureDakika = 30,
                Ucret = 650m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Kuduz Aşısı",
                Aciklama = "Yıllık zorunlu koruyucu kuduz aşısı uygulaması ve aşı karnesi kaydı.",
                SureDakika = 15,
                Ucret = 450m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Kısırlaştırma",
                Aciklama = "Operasyon öncesi muayene, steril cerrahi müdahale ve operasyon sonrası kontrol.",
                SureDakika = 120,
                Ucret = 3500m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Diş Temizliği",
                Aciklama = "Ultrasonik tartar temizliği, diş eti değerlendirmesi ve ağız sağlığı bakımı.",
                SureDakika = 60,
                Ucret = 1400m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Tıraş ve Bakım",
                Aciklama = "Irka uygun hijyenik tıraş, tırnak kesimi, kulak ve tüy bakımı.",
                SureDakika = 60,
                Ucret = 900m,
                Aktif = true
            },
            new Hizmet
            {
                Ad = "Karma Aşı",
                Aciklama = "Kedi ve köpekler için temel viral enfeksiyonlara karşı koruyucu karma aşılama.",
                SureDakika = 15,
                Ucret = 550m,
                Aktif = true
            }
        };

        await context.Hizmetler.AddRangeAsync(hizmetler);
        await context.SaveChangesAsync();
    }

    private static async Task SeedUzmanlikAlanlariAsync(AppDbContext context)
    {
        if (await context.UzmanlikAlanlari.AnyAsync())
        {
            return;
        }

        var uzmanliklar = new[]
        {
            new UzmanlikAlani { Ad = "İç Hastalıkları" },
            new UzmanlikAlani { Ad = "Cerrahi ve Ortopedi" },
            new UzmanlikAlani { Ad = "Diş Sağlığı" },
            new UzmanlikAlani { Ad = "Dermatoloji ve Bakım" }
        };

        await context.UzmanlikAlanlari.AddRangeAsync(uzmanliklar);
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Yalnızca Development ortamında, veritabanında henüz veteriner kaydı yoksa örnek hekim, üye, hayvan, aşı ve randevu verilerini ekler.
    /// İdempotent çalışır; tekrarlanan başlangıçlarda mevcut veriye dokunmaz.
    /// </summary>
    public static async Task SeedDevelopmentDemoAsync(
        AppDbContext context,
        UserManager<AppUser> userManager)
    {
        if (await context.Veterinerler.AnyAsync())
        {
            return;
        }

        var hizmetler = await context.Hizmetler.ToDictionaryAsync(h => h.Ad);
        var uzmanliklar = await context.UzmanlikAlanlari.ToDictionaryAsync(u => u.Ad);

        if (!hizmetler.ContainsKey("Genel Muayene") || !uzmanliklar.ContainsKey("İç Hastalıkları"))
        {
            return;
        }

        // Demo Veteriner ve Üye hesapları (şifreler yalnızca yerel Development demo verisi içindir)
        var drAyseUser = await DemoKullaniciOlusturAsync(
            userManager, "ayse.kaya@paticanvet.example", "1234", "Dr. Ayşe Kaya", "0264 555 01 11", Roller.Veteriner);
        var drKeremUser = await DemoKullaniciOlusturAsync(
            userManager, "kerem.sahin@paticanvet.example", "1234", "Dr. Kerem Şahin", "0264 555 01 12", Roller.Veteriner);
        var zeynepUser = await DemoKullaniciOlusturAsync(
            userManager, "zeynep@paticanvet.example", "1234", "Zeynep Demir", "0532 555 01 21", Roller.Uye);
        var mertUser = await DemoKullaniciOlusturAsync(
            userManager, "mert@paticanvet.example", "1234", "Mert Yılmaz", "0533 555 01 22", Roller.Uye);

        DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

        var drAyse = new Veteriner
        {
            AdSoyad = "Dr. Ayşe Kaya",
            Unvan = "Başhekim • İç Hastalıkları Uzmanı",
            Telefon = "0264 555 01 11",
            Aktif = true,
            KullaniciId = drAyseUser.Id,
            UzmanlikAlanlari =
            [
                uzmanliklar["İç Hastalıkları"],
                uzmanliklar["Diş Sağlığı"]
            ],
            Hizmetler =
            [
                hizmetler["Genel Muayene"],
                hizmetler["Kuduz Aşısı"],
                hizmetler["Karma Aşı"],
                hizmetler["Diş Temizliği"]
            ],
            Musaitlikler = haftaIci
                .Select(g => new Musaitlik { Gun = g, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 30) })
                .Append(new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(15, 0) })
                .ToList()
        };

        var drKerem = new Veteriner
        {
            AdSoyad = "Dr. Kerem Şahin",
            Unvan = "Uzman Veteriner Hekim • Cerrahi",
            Telefon = "0264 555 01 12",
            Aktif = true,
            KullaniciId = drKeremUser.Id,
            UzmanlikAlanlari =
            [
                uzmanliklar["Cerrahi ve Ortopedi"],
                uzmanliklar["İç Hastalıkları"]
            ],
            Hizmetler =
            [
                hizmetler["Genel Muayene"],
                hizmetler["Kısırlaştırma"],
                hizmetler["Kuduz Aşısı"],
                hizmetler["Karma Aşı"]
            ],
            Musaitlikler = haftaIci
                .Select(g => new Musaitlik { Gun = g, Baslangic = new TimeOnly(9, 30), Bitis = new TimeOnly(18, 0) })
                .ToList()
        };

        var vetSelin = new Veteriner
        {
            AdSoyad = "Vet. Hek. Selin Arslan",
            Unvan = "Veteriner Hekim • Dermatoloji ve Bakım",
            Telefon = "0264 555 01 13",
            Aktif = true,
            UzmanlikAlanlari =
            [
                uzmanliklar["Dermatoloji ve Bakım"],
                uzmanliklar["Diş Sağlığı"]
            ],
            Hizmetler =
            [
                hizmetler["Genel Muayene"],
                hizmetler["Tıraş ve Bakım"],
                hizmetler["Diş Temizliği"],
                hizmetler["Kuduz Aşısı"],
                hizmetler["Karma Aşı"]
            ],
            Musaitlikler = new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday }
                .Select(g => new Musaitlik { Gun = g, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(17, 0) })
                .ToList()
        };

        context.Veterinerler.AddRange(drAyse, drKerem, vetSelin);

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new EvcilHayvan
        {
            SahipId = zeynepUser.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "British Shorthair",
            DogumTarihi = new DateOnly(2023, 4, 15),
            Kilo = 4.3m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-8),
                    SonrakiDozTarihi = bugun.AddMonths(4),
                    Not = "Yan etki gözlenmedi, genel durum çok iyi."
                },
                new AsiKaydi
                {
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(12),
                    Not = "Yıllık hatırlatma dozu yaklaşıyor."
                },
                new AsiKaydi
                {
                    AsiAdi = "İç-Dış Parazit Uygulaması",
                    YapildigiTarih = bugun.AddMonths(-3).AddDays(-5),
                    SonrakiDozTarihi = bugun.AddDays(-5),
                    Not = "Üç aylık koruma tekrarı gecikti."
                }
            ]
        };

        var tarcin = new EvcilHayvan
        {
            SahipId = zeynepUser.Id,
            Ad = "Tarçın",
            Tur = "Köpek",
            Irk = "Golden Retriever",
            DogumTarihi = new DateOnly(2022, 8, 10),
            Kilo = 24.5m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(20),
                    Not = "Aşı karnesine işlendi."
                },
                new AsiKaydi
                {
                    AsiAdi = "Bronşit Aşısı",
                    YapildigiTarih = bugun.AddMonths(-5),
                    SonrakiDozTarihi = bugun.AddMonths(7),
                    Not = "Rutin uygulama."
                }
            ]
        };

        var boncuk = new EvcilHayvan
        {
            SahipId = mertUser.Id,
            Ad = "Boncuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2024, 2, 20),
            Kilo = 3.8m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(25),
                    Not = "İlk yetişkin karma dozu."
                }
            ]
        };

        var loki = new EvcilHayvan
        {
            SahipId = mertUser.Id,
            Ad = "Loki",
            Tur = "Köpek",
            Irk = "Beagle",
            DogumTarihi = new DateOnly(2021, 11, 5),
            Kilo = 11.2m,
            AsiKayitlari =
            [
                new AsiKaydi
                {
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-4),
                    SonrakiDozTarihi = bugun.AddMonths(8),
                    Not = "Yıllık koruyucu doz."
                }
            ]
        };

        context.EvcilHayvanlar.AddRange(pamuk, tarcin, boncuk, loki);
        await context.SaveChangesAsync();

        var gelecekIsGunu = EnYakinIsGunuBul(DateTime.Today.AddDays(1), ileri: true);
        var gecmisIsGunu1 = EnYakinIsGunuBul(DateTime.Today.AddDays(-6), ileri: false);
        var gecmisIsGunu2 = EnYakinIsGunuBul(DateTime.Today.AddDays(-4), ileri: false);
        var dunIsGunu = EnYakinIsGunuBul(DateTime.Today.AddDays(-1), ileri: false);

        var muayene = hizmetler["Genel Muayene"];
        var kuduz = hizmetler["Kuduz Aşısı"];
        var dis = hizmetler["Diş Temizliği"];
        var kisirlastirma = hizmetler["Kısırlaştırma"];
        var tiras = hizmetler["Tıraş ve Bakım"];

        var randevu1 = new Randevu
        {
            EvcilHayvanId = pamuk.Id,
            VeterinerId = drAyse.Id,
            HizmetId = muayene.Id,
            Baslangic = gecmisIsGunu1.AddHours(10),
            Bitis = gecmisIsGunu1.AddHours(10).AddMinutes(muayene.SureDakika),
            SureDakika = muayene.SureDakika,
            Ucret = muayene.Ucret,
            Durum = RandevuDurumu.Tamamlandi,
            SahipNotu = "Son iki gündür iştahında hafif azalma var.",
            OlusturmaTarihi = gecmisIsGunu1.AddDays(-2),
            MuayeneNotu = new MuayeneNotu
            {
                Tani = "Hafif mevsimsel üst solunum yolu hassasiyeti",
                Tedavi = "5 gün bağışıklık destekleyici şurup ve ılık ortam takibi",
                Notlar = "Ateş normal (38.4°C). İki hafta sonra rutin kontrol önerildi.",
                Tarih = gecmisIsGunu1.AddHours(10).AddMinutes(30)
            }
        };

        var randevu2 = new Randevu
        {
            EvcilHayvanId = tarcin.Id,
            VeterinerId = drAyse.Id,
            HizmetId = dis.Id,
            Baslangic = gecmisIsGunu1.AddHours(14),
            Bitis = gecmisIsGunu1.AddHours(14).AddMinutes(dis.SureDakika),
            SureDakika = dis.SureDakika,
            Ucret = dis.Ucret,
            Durum = RandevuDurumu.Tamamlandi,
            SahipNotu = "Ağız kokusu şikayeti ile kontrol.",
            OlusturmaTarihi = gecmisIsGunu1.AddDays(-3),
            MuayeneNotu = new MuayeneNotu
            {
                Tani = "Orta düzey tartar birikimi ve hafif diş eti kızarıklığı",
                Tedavi = "Ultrasonik tartar temizliği ve antiseptik diş eti bakımı uygulandı",
                Notlar = "Haftada 2 kez ev tipi diş fırçalama önerildi.",
                Tarih = gecmisIsGunu1.AddHours(15)
            }
        };

        var randevu3 = new Randevu
        {
            EvcilHayvanId = loki.Id,
            VeterinerId = drKerem.Id,
            HizmetId = kisirlastirma.Id,
            Baslangic = gecmisIsGunu2.AddHours(10),
            Bitis = gecmisIsGunu2.AddHours(10).AddMinutes(kisirlastirma.SureDakika),
            SureDakika = kisirlastirma.SureDakika,
            Ucret = kisirlastirma.Ucret,
            Durum = RandevuDurumu.Tamamlandi,
            SahipNotu = "Operasyon öncesi 12 saat aç bırakıldı.",
            OlusturmaTarihi = gecmisIsGunu2.AddDays(-5),
            MuayeneNotu = new MuayeneNotu
            {
                Tani = "Operasyon öncesi rutin kan değerleri ve fiziksel muayene uygun",
                Tedavi = "Steril cerrahi kısırlaştırma operasyonu ve koruyucu antibiyotik",
                Notlar = "7 gün koruyucu yaka kullanımı, 10. günde dikiş kontrolü planlandı.",
                Tarih = gecmisIsGunu2.AddHours(12)
            }
        };

        var randevu4 = new Randevu
        {
            EvcilHayvanId = boncuk.Id,
            VeterinerId = drAyse.Id,
            HizmetId = muayene.Id,
            Baslangic = dunIsGunu.AddHours(14),
            Bitis = dunIsGunu.AddHours(14).AddMinutes(muayene.SureDakika),
            SureDakika = muayene.SureDakika,
            Ucret = muayene.Ucret,
            Durum = RandevuDurumu.Onaylandi,
            SahipNotu = "Yıllık genel kontrol.",
            OlusturmaTarihi = dunIsGunu.AddDays(-2)
        };

        var randevu5 = new Randevu
        {
            EvcilHayvanId = pamuk.Id,
            VeterinerId = drAyse.Id,
            HizmetId = kuduz.Id,
            Baslangic = gelecekIsGunu.AddHours(10),
            Bitis = gelecekIsGunu.AddHours(10).AddMinutes(kuduz.SureDakika),
            SureDakika = kuduz.SureDakika,
            Ucret = kuduz.Ucret,
            Durum = RandevuDurumu.Onaylandi,
            SahipNotu = "Aşı karnesini yanımızda getireceğiz.",
            OlusturmaTarihi = DateTime.Now.AddHours(-6)
        };

        var randevu6 = new Randevu
        {
            EvcilHayvanId = tarcin.Id,
            VeterinerId = drKerem.Id,
            HizmetId = muayene.Id,
            Baslangic = gelecekIsGunu.AddHours(11).AddMinutes(30),
            Bitis = gelecekIsGunu.AddHours(12),
            SureDakika = muayene.SureDakika,
            Ucret = muayene.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = "Arka patide hafif hassasiyet kontrolü rica ediyoruz.",
            OlusturmaTarihi = DateTime.Now.AddHours(-2)
        };

        var randevu7 = new Randevu
        {
            EvcilHayvanId = boncuk.Id,
            VeterinerId = vetSelin.Id,
            HizmetId = tiras.Id,
            Baslangic = dunIsGunu.AddHours(16),
            Bitis = dunIsGunu.AddHours(17),
            SureDakika = tiras.SureDakika,
            Ucret = tiras.Ucret,
            Durum = RandevuDurumu.Reddedildi,
            RedNedeni = "Seçilen saatte acil operasyon nedeniyle uygunluk kalmamıştır; ertesi gün 10:00 için yeni randevu oluşturabilirsiniz.",
            OlusturmaTarihi = dunIsGunu.AddDays(-1)
        };

        context.Randevular.AddRange(randevu1, randevu2, randevu3, randevu4, randevu5, randevu6, randevu7);
        await context.SaveChangesAsync();
    }

    private static async Task<AppUser> DemoKullaniciOlusturAsync(
        UserManager<AppUser> userManager,
        string eposta,
        string sifre,
        string adSoyad,
        string telefon,
        string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(eposta);
        if (kullanici is null)
        {
            kullanici = new AppUser
            {
                UserName = eposta,
                Email = eposta,
                AdSoyad = adSoyad,
                Telefon = telefon,
                PhoneNumber = telefon,
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Demo kullanıcısı oluşturulamadı ({eposta}): {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
        {
            await userManager.AddToRoleAsync(kullanici, rol);
        }

        return kullanici;
    }

    private static DateTime EnYakinIsGunuBul(DateTime tarih, bool ileri)
    {
        var aday = tarih.Date;
        while (aday.DayOfWeek is DayOfWeek.Sunday or DayOfWeek.Saturday)
        {
            aday = aday.AddDays(ileri ? 1 : -1);
        }

        return aday;
    }
}
