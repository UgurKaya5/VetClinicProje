# VetKlinik — PatiCan Veteriner Kliniği Randevu ve Hasta Takip Sistemi

Sakarya Üniversitesi Web Programlama 2026-2027 Güz dönem projesi.
Öğrenci: Uğur Kaya, B201210073, Grup: 1-B
GitHub: https://github.com/UgurKaya5/VetClinicProje
Klinik Adı: PatiCan Veteriner Kliniği
Tema: Orman Yeşili (`#1B4332`) + Sıcak Keten (`#FAF8F4`) + Kehribar Vurgu (`#C57B32`)

## Teknoloji
- ASP.NET Core MVC, .NET 10 (LTS), C#
- EF Core + SQLite, Code First, Migration
- ASP.NET Core Identity (roller: Admin, Veteriner, Uye)
- ModelContextProtocol.AspNetCore (NuGet'teki son kararlı sürüm, Streamable HTTP, /mcp)
- Bootstrap 5, jQuery, jquery-validation-unobtrusive
- xUnit (tests/VetKlinik.Tests)

## Mimari kurallar (pazarlık yok)
1. İş kuralları YALNIZCA `Services/` altındaki servislerde yazılır. MVC controller'ları, API controller'ları ve MCP araçları aynı servisleri çağırır. Çakışma, müsaitlik, sahiplik kontrolü asla controller'da tekrar yazılmaz.
2. Servisler hata için exception atmaz; `Sonuc<T>` (`Basarili`, `Veri`, `Hata`) döner.
3. API ve MCP asla entity dönmez; `Dtos/` altındaki record'ları döner.
4. API durum kodları: 200 okuma, 201 + Location oluşturma, 400 doğrulama/çakışma, 401/403 yetki, 404 bulunamadı (başkasının kaydı da 404 döner).
5. Sahiplik: Üye rolündeki kullanıcının her sorgusu `SahipId == mevcutKullaniciId` ile süzülür. Veteriner yalnızca kendi randevularını görür. Kullanıcı kimliği `ICurrentUserService`'ten alınır, formdan/URL'den gelen sahip id'sine asla güvenilmez.
6. Doğrulama iki taraflıdır: ViewModel'lerde DataAnnotations (istemci tarafta unobtrusive validation çalışır) + serviste iş kuralı kontrolü.
7. Randevu çakışması: `[Baslangic, Baslangic + SureDakika)` aralığı; hekimin o günkü müsaitliği ve klinik saatleri içinde olmalı; aynı hekimin ve aynı hayvanın `Bekliyor` veya `Onaylandi` durumundaki randevularıyla kesişmemeli; geçmiş tarih olmamalı; hekim o hizmeti veriyor olmalı. Randevu adımı 15 dakika.

## Kod stili ve tasarım özgünlüğü
- Varlık, tablo ve arayüz metinleri Türkçe; C# anahtar kelimeleri ve kalıplar İngilizce.
- `async`/`await` her yerde; EF sorgularında okuma için `AsNoTracking`.
- Nullable açık, uyarısız build.
- Her public servis metoduna kısa XML yorum.
- Tasarım: Standart/kalıp Bootstrap görünümü yerine PatiCan Veteriner Kliniği'ne özgü orman yeşili + sıcak keten tasarım sistemi (`wwwroot/css/site.css` CSS değişkenleri, Fraunces + Plus Jakarta Sans tipografi, düzenli boşluklar, sade mikro etkileşimler) korunur.

## Sadelik ve YAGNI İlkeleri (Ponytail Tarzı)
- **Öncelik kuralı:** Yukarıdaki `Mimari kurallar` (servis katmanı, `Sonuc<T>`, `Dtos/`, `ICurrentUserService`, iki taraflı doğrulama ve xUnit testleri) her zaman önceliklidir; sadelik adına bu katmanlar atlanmaz.
- **Gereksiz soyutlama yok:** Ödevde istenmeyen ek katmanlar (Generic Repository, UnitOfWork, MediatR, AutoMapper vb.) eklenmez; EF Core + servis sınıfları doğrudan ve sade kullanılır.
- **Standart kütüphane önceliği:** Harici NuGet/JS paketi eklemeden önce `.NET 10`, EF Core, Bootstrap 5 ve jQuery'nin yerleşik özellikleri tercih edilir.
- **Tekrarı önle ve minimal diff üret:** Projede mevcut olan CSS sınıfları, yardımcılar ve modeller yeniden kullanılır; her fazda yalnızca o fazın gerektirdiği en yalın, sunumda satır satır açıklanabilir kod yazılır.

## Görsel Tasarım Disiplini (Taste Skill Tarzı)
- **Klişe AI/şablon yasağı:** Varsayılan Bootstrap mavi/mor gradyanları, ağır gölgeler, birbirinin aynısı kalıp kart dizileri ve basmakalıp pazarlama metinleri kullanılmaz.
- **Renk ve yüzey disiplini:** Tüm yeni ekranlar `wwwroot/css/site.css` içindeki PatiCan tasarım token'larını kullanır (orman yeşili `#1B4332`, sıcak keten `#FAF8F4`/`#F2EDE4`, kehribar vurgu `#C57B32`, ince `1px` kenarlıklar).
- **Tipografi ve boşluk:** Başlıklarda `Fraunces`, gövde/form/tablolarda `Plus Jakarta Sans` kullanılır; sıkışık yerleşim yerine bilinçli boşluklar, net hiyerarşi ve açıklayıcı boş durum (*empty state*) mesajları verilir.
- **Responsive ve tutarlılık:** Tüm tablolar `.table-responsive`, formlar anlaşılır etiket + Türkçe doğrulama geri bildirimi ile mobil ve masaüstünde taşmasız çalışır.

## Güvenlik
- Depoya parola, token veya API anahtarı koyma. `appsettings.Development.json`'da sır olmaz.
- Admin seed: `b201210073@sakarya.edu.tr` / `sau`. Bu yüzden Identity şifre kuralları gevşetildi (`RequiredLength = 3`, rakam/büyük harf/özel karakter zorunlu değil).
- MCP tokenları yalnızca SHA-256 hash olarak saklanır; düz hali bir kez gösterilir.
- `.gitignore`: `bin/`, `obj/`, `*.db`, `*.db-shm`, `*.db-wal`, `wwwroot/uploads/`, `.vs/`, `.idea/`

## Çalışma biçimi
- Her görevde önce kısa bir plan yaz, sonra uygula.
- Bitince: `dotnet build` uyarısız geçmeli, `dotnet test` yeşil olmalı.
- Migration gerekiyorsa anlamlı adla oluştur (`dotnet ef migrations add <Ad>`).
- `NOTLAR.md`'ye o faz için bir bölüm ekle: ne yapıldı, hangi dosyalar, neden böyle tasarlandı, sunumda sorulabilecek 3 soru ve cevapları.
- Commit'i kullanıcı onayladıktan sonra at; tek commit, Türkçe ve açıklayıcı mesaj.
- Kapsam dışı değişiklik yapma; emin olmadığın yerde sor.
