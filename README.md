# PatiCan Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

| Bilgi | Değer |
|---|---|
| **Öğrenci** | Uğur Kaya |
| **Öğrenci No** | B201210073 |
| **Ders / Grup** | Sakarya Üniversitesi — Web Programlama (2026-2027 Güz) / Grup 1-B |
| **GitHub Deposu** | https://github.com/UgurKaya5/VetClinicProje |

---

## 1. Proje Hakkında

**PatiCan Veteriner Kliniği**, evcil hayvan sahiplerinin dostlarını kaydedip aşı takvimlerini takip edebildiği, veteriner hekimlerin gerçek müsaitlik saatlerine göre çakışmasız randevu alabildiği bir ASP.NET Core MVC web uygulamasıdır.

- **Üyeler (`Uye`):** Evcil hayvan profili oluşturur (fotoğraf yükleme destekli), geçmiş ve yaklaşan aşı takvimini izler, yazdırılabilir **Resmî Aşı Karnesi** üretir, hekim müsaitliklerine göre 15 dakikalık adımlarla canlı slot seçerek randevu alır, randevularını ve muayene notlarını takip eder, profil/şifre bilgilerini ve kişisel **MCP erişim anahtarlarını** yönetir.
- **Veteriner Hekimler (`Veteriner`):** Yalnızca kendilerine gelen randevuları (*Bugün / Onay Bekleyen / Yaklaşan / Geçmiş*) görüntüler; onaylar, zorunlu gerekçeyle reddeder, başlangıç saati geçmiş onaylı randevuları **Muayene Notu** (*Tanı, Tedavi, Notlar*) girerek tamamlar ve aktif randevusu bulunan hastaların aşı kayıtlarını yönetir.
- **Yöneticiler (`Admin`):** Pano özetlerini, tüm randevuları (filtreleme, onay/ret, düzenleme, tamamlama, silme), veteriner hekim ve müsaitlik kurallarını, hizmetleri, uzmanlık alanlarını, klinik çalışma saatlerini, kayıtlı üyeleri, tüm evcil hayvanları ve LINQ `GroupBy` tabanlı görsel **Hizmet & Ciro Raporu**nu (`/Admin/Rapor`) tek panelden yönetir.

---

## 2. Mimari, Güvenlik ve Teknolojiler

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core 10 (Code First + Migrations)
- **Kimlik & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri) + özel `"McpToken"` Bearer şeması
- **REST API & Dokümantasyon:** ASP.NET Core API Controllers, `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore` (`/scalar/v1`)
- **AI / MCP Entegrasyonu:** Resmi `ModelContextProtocol.AspNetCore` (Streamable HTTP, `/mcp`)
- **Önyüz:** Razor Views, Bootstrap 5, jQuery, `jquery-validation-unobtrusive`, özel PatiCan orman yeşili tasarım sistemi
- **Otomatik Testler:** xUnit + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>` + SQLite in-memory)

### Mimari ve Güvenlik İlkeleri
- **Tek İş Mantığı Kaynağı (`Services/`):** MVC controller'ları, REST API uçları ve MCP araçları doğrudan `AppDbContext`'e erişmez; tamamı aynı servis katmanını (`IRandevuService`, `IMusaitlikService`, `IEvcilHayvanService`, `IAsiService`, `IVeterinerService`, `IRaporService`, `IMcpTokenService` vb.) ve `Sonuc<T>` dönüş desenini paylaşır.
- **DTO İzolasyonu:** REST API ve MCP katmanları dışarıya hiçbir zaman EF Core entity döndürmez; yalnızca `Dtos/` altındaki `record` DTO tiplerini kullanır.
- **Sahiplik ve IDOR Koruması:** Tüm üye kayıtlarında `SahipId == ICurrentUserService.KullaniciId` süzülür; başkasının kaydına erişimde `404 Not Found` (tarayıcıda özel Türkçe 404 sayfası, API'de saf HTTP 404) dönülür.
- **Çakışma ve Eşzamanlılık Koruması:** Randevu aralıkları yarı açık `[Baslangic, Bitis)` olarak doğrulanır, aynı anda gelen eşzamanlı istekler `SemaphoreSlim` kilidiyle serileştirilir; çakışmada aynı günün en yakın boş saati önerilir.
- **Ek Güvenlik Önlemleri:** Tüm MVC `POST` aksiyonlarında `[ValidateAntiForgeryToken]`, girişte hatalı şifre kilitlemesi (`5` deneme / `5 dk`), fotoğraf yüklemede 2 MB sınırı + GUID dosya adı + JPEG/PNG/WEBP magic-byte doğrulaması, MCP anahtarlarında yalnızca SHA-256 hash saklama ve pasife alınan hekim/hizmet için bekleyen randevuların otomatik kapatılması.

---

## 3. Kurulum ve Çalıştırma

**Ön koşul:** Bilgisayarınızda [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) kurulu olmalıdır. Harici veritabanı kurulumu veya ücretli API anahtarı gerekmez; SQLite veritabanı (`vetklinik.db`) ilk çalıştırmada otomatik oluşturulur ve migration uygulanır.

### Terminalden Çalıştırma
```bash
# 1. Depoyu klonlayın
git clone https://github.com/UgurKaya5/VetClinicProje.git
cd VetClinicProje

# 2. Projeyi derleyin ve tüm otomatik testleri çalıştırın
dotnet build VetKlinik.sln
dotnet test VetKlinik.sln

# 3. Web uygulamasını başlatın
dotnet run --project src/VetKlinik.Web
```

### Visual Studio ile Çalıştırma
1. Kök dizindeki `VetKlinik.sln` çözüm dosyasını Visual Studio ile açın.
2. Başlangıç projesi olarak `VetKlinik.Web` seçilidir; `F5` veya **Start** ile uygulamayı başlatın.
3. Uygulama varsayılan olarak `http://localhost:5028` adresinde (HTTPS profilinde `https://localhost:7104`) açılır.

---

## 4. Roller ve Geliştirme Demo Hesapları

Uygulama `Development` ortamında ilk kez çalıştırıldığında temel klinik verileri (7 gün çalışma saati, 6 hizmet, 4 uzmanlık alanı) ile birlikte 3 veteriner hekim, 2 üye, 4 evcil hayvan, geçmiş/yaklaşan/gecikmiş aşı kayıtları ve tüm randevu durumlarını kapsayan 7 örnek randevu veritabanına **idempotent** olarak otomatik eklenir:

| Rol | Ad Soyad | E-posta | Şifre | Amaç |
|---|---|---|---|---|
| **Admin** | Uğur Kaya | `b201210073@sakarya.edu.tr` | `sau` | Tüm yönetim paneli, randevular, üyeler, hizmet/ciro raporu |
| **Veteriner** | Dr. Ayşe Kaya | `ayse.kaya@paticanvet.example` | `1234` | Veteriner paneli, onay/ret, muayene notu, aşı kaydı |
| **Veteriner** | Dr. Kerem Şahin | `kerem.sahin@paticanvet.example` | `1234` | Veteriner paneli (bekleyen randevu onayı/reddi) |
| **Üye** | Zeynep Demir | `zeynep@paticanvet.example` | `1234` | Hayvanlarım (`Pamuk`, `Tarçın`), aşı karnesi, randevu alma, MCP |
| **Üye** | Mert Yılmaz | `mert@paticanvet.example` | `1234` | Hayvanlarım (`Boncuk`, `Loki`), IDOR/izolasyon testi |

*(Not: Bu demo hesapları yalnızca yerel `Development` değerlendirmesi içindir; depoda gerçek kişisel veri, canlı parola veya harici API anahtarı bulunmaz.)*

---

## 5. Veritabanı Modeli

Uygulama EF Core Code First ve SQLite kullanır. `Randevu` tablosundaki üç yabancı anahtar (`EvcilHayvanId`, `VeterinerId`, `HizmetId`) veri bütünlüğü için `DeleteBehavior.Restrict` ile yapılandırılmıştır. Randevu oluşturulduğu andaki `SureDakika` ve `Ucret` değerleri `Randevu` satırına kopyalanır; böylece ileride yapılan tarife güncellemeleri geçmiş ciro raporlarını bozmaz.

### ER Diyagramı

```mermaid
erDiagram
    AppUser ||--o{ EvcilHayvan : sahibi
    AppUser |o--o| Veteriner : hesabi
    AppUser ||--o{ McpErisimAnahtari : uretir
    Veteriner }o--o{ Hizmet : verir
    Veteriner }o--o{ UzmanlikAlani : uzmani
    Veteriner ||--o{ Musaitlik : calisir
    Veteriner ||--o{ Randevu : alir
    Hizmet ||--o{ Randevu : icin
    EvcilHayvan ||--o{ Randevu : icin
    EvcilHayvan ||--o{ AsiKaydi : olur
    Randevu ||--o| MuayeneNotu : sonucu
```

### Tablo Açıklamaları

| Tablo / Varlık | Açıklama |
|---|---|
| `AppUser` (`AspNetUsers`) | Identity kullanıcı tablosu (`AdSoyad`, `Telefon`, roller: `Admin`, `Veteriner`, `Uye`) |
| `CalismaSaati` | Kliniğin haftanın 7 günü için açılış, kapanış ve kapalı gün ayarları |
| `Hizmet` | Klinik hizmetleri (`Ad`, `SureDakika` 15 dk katı, `Ucret`, `Aktif`) |
| `UzmanlikAlani` | Hekim uzmanlık etiketleri (ör. *İç Hastalıkları*, *Cerrahi ve Ortopedi*) |
| `Veteriner` | Hekim profili; isteğe bağlı `KullaniciId` bağlantısı, N–N `Hizmetler` ve `UzmanlikAlanlari` |
| `Musaitlik` | Hekimin gün bazlı çalışma aralıkları (klinik saatleri içinde, çakışmasız) |
| `EvcilHayvan` | Üyeye ait hasta kaydı (`SahipId`, `Ad`, `Tur`, `Irk`, `DogumTarihi`, `Kilo`, `FotografYolu`) |
| `AsiKaydi` | Hayvana uygulanan aşılar (`YapildigiTarih`, isteğe bağlı `SonrakiDozTarihi` ve `Not`) |
| `Randevu` | Çakışmasız randevu kaydı (`Baslangic`, `Bitis`, anlık `SureDakika`/`Ucret`, `Durum`, `RedNedeni`) |
| `MuayeneNotu` | Tamamlanan randevuya 1–1 bağlı tıbbi kayıt (`Tani`, `Tedavi`, `Notlar`, `Tarih`) |
| `McpErisimAnahtari` | Kullanıcıya özel MCP erişim anahtarları (benzersiz indeksli `TokenHash`, `SonKullanma`, `IptalEdildi`) |

---

## 6. Ekran Görüntüleri

### Ana Sayfa ve Klinik Takvimi
![PatiCan Veteriner Kliniği Ana Sayfa](docs/ekranlar/01-anasayfa.png)

### Hekimlerimiz (Herkese Açık Kadro ve Çalışma Saatleri)
![Hekimlerimiz](docs/ekranlar/02-hekimlerimiz.png)

### Hasta Kartı, Aşı Takvimi ve Yazdırılabilir Aşı Karnesi
![Evcil Hayvan Aşı Takvimi](docs/ekranlar/03-hayvan-asi-takvimi.png)

### Randevu Alma Ekranı (`/api/musaitlik` Canlı Slot Seçici ve Özet Kartı)
![Randevu Al](docs/ekranlar/04-randevu-al.png)

### Veteriner Paneli (Randevu Yönetimi ve Muayene Notu)
![Veteriner Paneli](docs/ekranlar/05-veteriner-panel.png)

### Admin Paneli — Randevu Yönetimi ve Filtreleme
![Admin Randevular](docs/ekranlar/06-admin-randevular.png)

### Admin Paneli — Hizmet & Ciro Raporu (`/Admin/Rapor`)
![Admin Hizmet ve Ciro Raporu](docs/ekranlar/07-admin-rapor.png)

### Etkileşimli REST API Dokümantasyonu (OpenAPI + Scalar)
![Scalar OpenAPI](docs/ekranlar/08-scalar-api.png)

### Kişisel MCP Erişim Anahtarları Yönetimi (`/Profil/McpErisimi`)
![MCP Erişimi](docs/ekranlar/09-mcp-erisimi.png)

---

## 7. REST API Uçları

Tüm API uçları `Controllers/Api/` altında yer alır, ortak `Services/` katmanını çağırır ve yalnızca `Dtos/` altındaki `record` DTO tiplerini döner. Oturumsuz `/api` isteklerinde login yönlendirmesi (`302`) yerine doğrudan `401 Unauthorized` (yetkisiz rolde `403 Forbidden`) üretilir. Geliştirme ortamında etkileşimli dokümantasyona `/scalar/v1` (ham OpenAPI şeması: `/openapi/v1.json`) adresinden ulaşılabilir; hazır istek koleksiyonu `src/VetKlinik.Web/VetKlinik.Web.http` dosyasındadır.

| Metot ve Yol | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|
| `GET /api/veterinerler?uzmanlik=&hizmetId=` | Herkese açık | Aktif hekimleri uzmanlık adı ve hizmete göre LINQ ile filtreler | `200` |
| `GET /api/veterinerler/{id}` | Herkese açık | Tek aktif hekimin uzmanlık, hizmet ve çalışma günleri | `200`, `404` |
| `GET /api/musaitlik?hizmetId=&tarih=` | Herkese açık | Seçilen hizmet ve gün için 15 dk adımlı boş saatler | `200`, `400` |
| `GET /api/hayvanlar/{id}/asilar` | Giriş gerekli | Hayvanın geçmiş ve yaklaşan aşı takvimi (sahiplik/rol kontrollü) | `200`, `401`, `404` |
| `GET /api/randevular` | Giriş gerekli | Oturumdaki kullanıcının rolüne göre randevu listesi | `200`, `401` |
| `GET /api/randevular/{id}` | Giriş gerekli | Tekil randevu detayı (başkasının kaydında `404`) | `200`, `401`, `404` |
| `POST /api/randevular` | `Uye` | Çakışma ve müsaitlik kontrolüyle yeni randevu oluşturur | `201 + Location`, `400`, `401`, `403` |
| `GET /api/raporlar/hizmetler?baslangic=&bitis=` | `Admin` | `Onaylandi` + `Tamamlandi` randevuların hizmet bazlı sayı ve ciro raporu | `200`, `400`, `401`, `403` |

### Örnek İstek / Yanıt (`POST /api/randevular`)

İstek:
```json
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T10:00:00",
  "sahipNotu": "Yıllık rutin kontrol"
}
```

Başarılı yanıt (`201 Created`, `Location: /api/randevular/12`):
```json
{
  "id": 12,
  "evcilHayvanId": 1,
  "hayvanAdi": "Pamuk",
  "hayvanTuru": "Kedi",
  "veterinerId": 1,
  "veterinerAdSoyad": "Dr. Ayşe Kaya",
  "hizmetId": 1,
  "hizmetAd": "Genel Muayene",
  "baslangic": "2026-12-21T10:00:00",
  "bitis": "2026-12-21T10:30:00",
  "sureDakika": 30,
  "ucret": 650,
  "durum": 0,
  "durumMetni": "Onay Bekliyor"
}
```

Çakışma yanıtı (`400 Bad Request` — RFC 7807 `ProblemDetails`):
```json
{
  "title": "Randevu oluşturulamadı",
  "status": 400,
  "detail": "Dr. Ayşe Kaya 10:00–10:30 arasında dolu. En yakın boş saat: 10:30"
}
```

---

## 8. MCP Sunucusu (`/mcp`) ve Yapay Zekâ İstemci Bağlantısı

Uygulama, resmi `ModelContextProtocol.AspNetCore` SDK'sı ile Streamable HTTP üzerinden `/mcp` adresinde yerel bir **Model Context Protocol (MCP)** sunucusu yayınlar (`AI İstemcisi → /mcp → Services → SQLite`). Harici LLM API anahtarı veya ücretli servis gerektirmez.

- **Kimlik Doğrulama:** `/mcp` ucu yalnızca `Authorization: Bearer <TOKEN>` başlığı ile erişime açıktır (çerezle veya anahtarsız/iptal edilmiş isteklerde `401 Unauthorized` döner).
- **Anahtar Güvenliği:** Kullanıcılar giriş yaptıktan sonra **MCP Erişimi** (`/Profil/McpErisimi`) sayfasından kişisel anahtar (`ptc_...`) üretebilir ve istedikleri zaman iptal edebilir. Düz anahtar yalnızca üretim anında **bir kez** gösterilir; veritabanında yalnızca **SHA-256 özeti** tutulur.
- **Veri İzolasyonu:** Tüm MCP araçları mevcut `Services/` katmanını ve `ICurrentUserService`'i çağırır; yalnızca anahtarın sahibi olan kullanıcının verilerine erişir.

### Sunulan 6 MCP Aracı

| Araç Adı | Parametreler | Açıklama |
|---|---|---|
| `hayvanlarim` | — | Anahtar sahibinin kendi evcil hayvanlarını listeler |
| `hizmetler` | — | Kliniğin aktif hizmetlerini süre ve ücret bilgileriyle döner |
| `uygun_saatler` | `hizmetId`, `tarih` (`YYYY-AA-GG`) | Seçilen hizmet ve tarih için uygun hekim ve boş slotları döner |
| `asi_takvimi` | `hayvanAdi` | Kullanıcının kendi hayvanının geçmiş ve yaklaşan aşı takvimini döner |
| `randevularim` | — | Kullanıcının kendi evcil hayvanlarına ait randevuları listeler |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat`, `notlar?` | Çakışma doğrulamasıyla `Bekliyor` durumunda yeni randevu oluşturur; doluysa en yakın boş saati önerir |

### MCP Inspector ile Test Etme
1. Uygulamayı başlatın (`dotnet run --project src/VetKlinik.Web`), tarayıcıda `zeynep@paticanvet.example` / `1234` ile giriş yapın.
2. **MCP Erişimi** (`/Profil/McpErisimi`) sayfasından yeni bir anahtar üretip kopyalayın.
3. Terminalde MCP Inspector'ı çalıştırın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
4. Inspector arayüzünde taşıma türünü **Streamable HTTP**, URL alanını `http://localhost:5028/mcp`, özel başlık (Header) alanını `Authorization: Bearer <TOKEN>` olarak girip **Connect** deyin; 6 aracın tamamını canlı çağırabilirsiniz.

### Claude Desktop Yapılandırma Örneği
```json
{
  "mcpServers": {
    "patican-vetklinik": {
      "command": "npx",
      "args": [
        "-y",
        "mcp-remote",
        "http://localhost:5028/mcp",
        "--header",
        "Authorization: Bearer <TOKEN>"
      ]
    }
  }
}
```

---

## 9. Otomatik Testler ve Proje Yapısı

`tests/VetKlinik.Tests` projesi **49 otomatik test** içerir (`0` uyarı, `0` hata):
- **Birim Testleri:** Klinik çalışma saatleri, hizmet/uzmanlık/veteriner/müsaitlik kuralları, evcil hayvan sahiplik ve fotoğraf (uzantı + magic-byte) kuralları, aşı takvimi ve yetki sınırları, randevu çakışma/slot/durum geçişleri.
- **HTTP Entegrasyon Testleri (`WebApplicationFactory`):** REST API durum kodları (`200`, `201 + Location`, `400 ProblemDetails`, `401`, `403`, `404`), LINQ `GroupBy` hizmet/ciro raporu, MCP Streamable HTTP (`initialize`, `tools/list`, `tools/call`, kullanıcı izolasyonu, iptal sonrası `401`), IDOR koruması, Türkçe özel 404 sayfası, eşzamanlı (`Task.WhenAll`) randevu yarışı koruması, pasif hekim engeli ve hesap kilitleme.

```text
VetClinicProje/
├── VetKlinik.sln
├── README.md                                 # Proje raporu
├── docs/ekranlar/                            # Uygulama ekran görüntüleri (01–09)
├── src/VetKlinik.Web/
│   ├── Program.cs                            # DI, Identity, Cookie/MCP Auth, OpenAPI/Scalar, /mcp
│   ├── VetKlinik.Web.http                    # Hazır REST API + MCP HTTP istekleri
│   ├── Data/                                 # AppDbContext, Migrations, SeedData
│   ├── Models/Entities/                      # 11 EF Core varlık sınıfı ve enum
│   ├── Dtos/                                 # API, Randevu, Aşı ve MCP record DTO'ları
│   ├── Services/                             # Tüm iş kurallarının tek katmanı
│   ├── Security/                             # McpTokenAuthenticationHandler (Bearer + SHA-256)
│   ├── Mcp/                                  # KlinikMcpAraclari (6 MCP aracı)
│   ├── Controllers/                          # İnce MVC controller'ları + Controllers/Api/
│   ├── Areas/Admin/                          # Admin Paneli (Pano, Randevu, Rapor, Üye, Veteriner, Hayvan, Hizmet, Uzmanlık, Saat)
│   ├── ViewModels/                           # Doğrulama kurallı form/görünüm modelleri
│   ├── Views/                                # PatiCan orman yeşili Razor görünümleri
│   └── wwwroot/                              # site.css, randevu.js (uploads/ gitignored)
└── tests/VetKlinik.Tests/                    # 49 xUnit birim + HTTP/API/MCP/IDOR entegrasyon testi
```
