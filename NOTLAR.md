# VetKlinik (PatiCan Veteriner Kliniği) — Geliştirme ve Sunum Notları

Bu dosya, her fazda yapılan çalışmaları, mimari kararların gerekçelerini ve sunumda sorulabilecek olası soruları takip etmek için tutulur.

---

## Faz 1 — Proje İskeleti, README ve Özgün Tema

### Ne Yapıldı?
- `VetKlinik.sln` çözüm dosyası oluşturuldu ve iki proje bağlandı:
  - `src/VetKlinik.Web`: ASP.NET Core MVC (.NET 10 LTS, kimlik doğrulama yok — Identity Faz 3'te eklenecek).
  - `tests/VetKlinik.Tests`: xUnit test projesi (`VetKlinik.Web` projesine referanslı).
- `.gitignore` dosyası `dotnet new gitignore` ile oluşturuldu; ek olarak SQLite dosyaları (`*.db`, `*.db-shm`, `*.db-wal`), yüklenen fotoğraflar (`wwwroot/uploads/`), `bin/`, `obj/`, `.vs/` ve `.idea/` dışlandı.
- Depo köküne tüm mimari ve güvenlik kurallarını içeren `CLAUDE.md` ve proje tanıtım/kurulum adımlarını içeren `README.md` eklendi.
- **PatiCan Veteriner Kliniği** için standart Bootstrap görünümünden ayrışan orman yeşili (`#1B4332`), sıcak keten (`#FAF8F4`) ve kehribar vurgu (`#C57B32`) renk paleti `wwwroot/css/site.css` içinde CSS değişkenleri (`:root`) ile tanımlandı.
- `_Layout.cshtml` (üst bilgi şeridi, sabit gezinme çubuğu, özel SVG pati amblemi, koyu orman yeşili alt bilgi) ve `Views/Home/Index.cshtml` (asimetrik hero, 3 adımlı süreç bandı, "Hizmetlerimiz" ve "Hekimlerimiz" yer tutucu kartları) tasarlandı.
- `tests/VetKlinik.Tests/HomeControllerTests.cs` ile ilk temel test yazıldı.

### Oluşturulan / Düzenlenen Başlıca Dosyalar
- `VetKlinik.sln`, `.gitignore`, `CLAUDE.md`, `README.md`, `NOTLAR.md`
- `src/VetKlinik.Web/VetKlinik.Web.csproj` (`net10.0`, `Nullable=enable`)
- `src/VetKlinik.Web/wwwroot/css/site.css` (CSS değişkenleri ve tema sistemi)
- `src/VetKlinik.Web/Views/Shared/_Layout.cshtml` ve `_Layout.cshtml.css`
- `src/VetKlinik.Web/Views/Home/Index.cshtml` ve `Privacy.cshtml`
- `tests/VetKlinik.Tests/VetKlinik.Tests.csproj` ve `HomeControllerTests.cs`

### Neden Böyle Tasarlandı?
1. **Tek MVC Projesi + Ayrı Test Projesi:** MVC sayfaları, REST API ve MCP sunucusunun aynı uygulamada tek servis katmanını paylaşması hem "iş kuralları tek yerde" mimarisini sadeleştirir hem de tek `dotnet run` komutuyla çalıştırılabilirlik sağlar.
2. **CSS Değişkenleri (`:root`) ve Bootstrap Değişken Eşlemeleri (`--bs-primary`, `--bs-body-bg`):** Renk ve tipografi kararlarını tek yerde toplar; ileride eklenecek Admin/Veteriner/Üye formları ve Bootstrap bileşenleri otomatik olarak orman yeşili temaya uyum sağlar.
3. **`.gitignore` ile `.db` ve `wwwroot/uploads/` Dışlama:** Veritabanı ve kullanıcı yüklemeleri ortama özgüdür; repoya girmemesi hem depoyu temiz tutar hem de yerel test verilerinin/gizli bilgilerin sızmasını engeller.

### Sunumda Sorulabilecek 3 Soru ve Cevapları
1. **Soru:** Neden tüm CSS renklerini doğrudan sınıfların içine yazmak yerine `:root` altında CSS değişkenleri olarak tanımladınız?
   **Cevap:** Tekrarı önlemek ve tema tutarlılığını korumak için. Örneğin `--pc-forest-800` ve Bootstrap'in `--bs-primary` değişkenini tek noktadan belirlediğimizde, tüm butonlar, bağlantılar ve odak halkaları aynı kurumsal renkle görünür; renk değişikliği tek satırda yapılabilir.
2. **Soru:** Test projesi (`VetKlinik.Tests`) neden ayrı bir `.csproj` olarak oluşturuldu?
   **Cevap:** Test kütüphaneleri (xUnit, test runner) üretim uygulamasına (`VetKlinik.Web`) bağımlılık olarak eklenmemelidir. Ayrı proje sayesinde testler Web projesine referans verip servis ve controller'ları doğrularken, canlı yayın çıktısı hafif ve temiz kalır.
3. **Soru:** `VetKlinik.Web` projesinde neden başlangıçta Identity eklenmeden boş MVC şablonu seçildi?
   **Cevap:** Varsayılan Individual Accounts şablonu hazır Razor Class Library (RCL) ekranları ve gereksiz boilerplate üretir. Kimlik ve rolleri Faz 3'te kendi `AccountController` ve ViewModel'lerimizle yazmak kodu tamamen görünür kılar ve sunumda her satırı açıklayabilmemizi sağlar.
