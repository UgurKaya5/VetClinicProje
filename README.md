# PatiCan Veteriner Kliniği — Randevu ve Hasta Takip Sistemi

| Bilgi | Değer |
|---|---|
| **Öğrenci** | Uğur Kaya |
| **Öğrenci No** | B201210073 |
| **Ders / Grup** | Sakarya Üniversitesi — Web Programlama (2026-2027 Güz) / Grup 1-B |
| **GitHub Deposu** | https://github.com/UgurKaya5/VetClinicProje |

## Proje Hakkında

**PatiCan Veteriner Kliniği**, evcil hayvan sahiplerinin dostlarını kaydedip aşı takvimlerini takip edebildiği ve veteriner hekimlerin müsaitlik saatlerine göre çakışmasız randevu alabildiği bir web uygulamasıdır. Veteriner hekimler kendilerine gelen randevuları onaylayıp muayene notu girebilirken, yöneticiler klinik çalışma saatlerini, hizmetleri, hekimleri ve ciro raporlarını tek panelden yönetir. Tüm iş kuralları ortak bir servis katmanında toplanarak hem MVC arayüzü, hem REST API hem de MCP (Model Context Protocol) sunucusu tarafından paylaşılır.

## Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQLite, Entity Framework Core (Code First + Migrations)
- **Kimlik & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- **API & Dokümantasyon:** ASP.NET Core REST API, OpenAPI + Scalar
- **AI / MCP Entegrasyonu:** `ModelContextProtocol.AspNetCore` (Streamable HTTP, `/mcp`)
- **Önyüz:** Razor Views, Bootstrap 5, jQuery, `jquery-validation-unobtrusive`, özel orman yeşili tasarım sistemi
- **Test:** xUnit (`tests/VetKlinik.Tests`)

## Veritabanı Modeli (ER Diyagramı)

Uygulama EF Core Code First ve SQLite kullanır. `Randevu` varlığı, hizmetin süresi ve ücretini randevu oluşturulduğu andaki değerleriyle kopyalayarak geçmiş ciro raporlarının sonradan yapılan fiyat değişikliklerinden etkilenmemesini sağlar.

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

*(Ek olarak `CalismaSaati` tablosu kliniğin haftanın 7 günü için açılış/kapanış ve kapalı gün ayarlarını bağımsız olarak tutar.)*

## Nasıl Çalıştırılır

Ön koşul: Bilgisayarınızda [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) kurulu olmalıdır.

```bash
# 1. Depoyu klonlayın
git clone https://github.com/UgurKaya5/VetClinicProje.git
cd VetClinicProje

# 2. Projeyi derleyin ve testleri çalıştırın
dotnet build
dotnet test

# 3. Web uygulamasını başlatın
dotnet run --project src/VetKlinik.Web
```

Uygulama başlatıldığında terminalde gösterilen yerel adresi (ör. `https://localhost:xxxx` veya `http://localhost:xxxx`) tarayıcıda açabilirsiniz.

### Roller ve Geliştirme Demo Hesapları

Uygulama `Development` ortamında ilk kez çalıştırıldığında örnek hekimler, üyeler, evcil hayvanlar, aşı kayıtları ve randevular veritabanına otomatik (idempotent) eklenir:

| Rol | Ad Soyad | E-posta | Şifre | Amaç |
|---|---|---|---|---|
| **Admin** | Uğur Kaya | `b201210073@sakarya.edu.tr` | `sau` | Tüm yönetim paneli, randevular, hizmet/ciro raporu |
| **Veteriner** | Dr. Ayşe Kaya | `ayse.kaya@paticanvet.example` | `1234` | Veteriner paneli, onay/ret, muayene notu, aşı kaydı |
| **Veteriner** | Dr. Kerem Şahin | `kerem.sahin@paticanvet.example` | `1234` | Veteriner paneli (bekleyen randevu onayı/reddi) |
| **Üye** | Zeynep Demir | `zeynep@paticanvet.example` | `1234` | Hayvanlarım (`Pamuk`, `Tarçın`), aşı karnesi, randevularım, MCP |
| **Üye** | Mert Yılmaz | `mert@paticanvet.example` | `1234` | Hayvanlarım (`Boncuk`, `Loki`), IDOR izolasyon doğrulaması |

*(Not: Bu demo hesapları yalnızca yerel geliştirme/değerlendirme verisi içindir; gerçek kişisel veri veya harici gizli anahtar içermez.)*

### Öne Çıkan Ek Özellikler

- **Görsel Hizmet & Ciro Raporu (`/Admin/Rapor`):** `IRaporService` (LINQ `GroupBy`) verisini tarih aralığı filtreleri, KPI kartları ve hizmet bazlı ciro payı çubuklarıyla görselleştirir.
- **Yazdırılabilir Resmî Aşı Karnesi (`/EvcilHayvan/AsiKarnesi/{id}`):** `@media print` kurallarıyla gezinme/altbilgi gizlenerek tek tıkla yazdırılabilir veya PDF kaydedilebilir klinik aşı karnesi üretir.



## REST API Uçları

Tüm API uçları `Controllers/Api/` altında yer alır, ortak `Services/` katmanını çağırır ve yalnızca `Dtos/` altındaki `record` DTO tiplerini döner (entity dışarı açılmaz). Geliştirme ortamında etkileşimli OpenAPI dokümantasyonuna `/scalar/v1` (ham şema: `/openapi/v1.json`) adresinden erişilebilir; örnek HTTP istekleri `src/VetKlinik.Web/VetKlinik.Web.http` dosyasındadır.

| Metot ve Yol | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|
| `GET /api/veterinerler?uzmanlik=&hizmetId=` | Herkese açık | Aktif hekimleri uzmanlık adı ve hizmete göre filtreler | `200` |
| `GET /api/veterinerler/{id}` | Herkese açık | Tek aktif hekimin uzmanlık, hizmet ve çalışma günleri | `200`, `404` |
| `GET /api/musaitlik?hizmetId=&tarih=` | Herkese açık | Seçilen hizmet ve gün için 15 dk adımlı boş saatler | `200`, `400` |
| `GET /api/hayvanlar/{id}/asilar` | Giriş gerekli | Hayvanın geçmiş ve yaklaşan aşı takvimi (sahiplik kontrollü) | `200`, `401`, `404` |
| `GET /api/randevular` | Giriş gerekli | Oturumdaki kullanıcının rolüne göre randevu listesi | `200`, `401` |
| `GET /api/randevular/{id}` | Giriş gerekli | Tekil randevu detayı (başkasının kaydında `404`) | `200`, `401`, `404` |
| `POST /api/randevular` | `Uye` | Çakışma ve müsaitlik kontrolüyle yeni randevu oluşturur | `201 + Location`, `400`, `401`, `403` |
| `GET /api/raporlar/hizmetler?baslangic=&bitis=` | `Admin` | `Onaylandi` + `Tamamlandi` randevuların hizmet bazlı sayı ve ciro raporu | `200`, `400`, `401`, `403` |

### Örnek İstek / Yanıt (`POST /api/randevular`)

İstek:
```json
{
  "evcilHayvanId": 2,
  "hizmetId": 1,
  "veterinerId": 3,
  "baslangic": "2026-12-21T10:00:00",
  "sahipNotu": "Yıllık rutin kontrol"
}
```

Başarılı yanıt (`201 Created`, `Location: /api/randevular/12`):
```json
{
  "id": 12,
  "evcilHayvanId": 2,
  "hayvanAdi": "Pamuk",
  "hayvanTuru": "Kedi",
  "veterinerId": 3,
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

## MCP Sunucusu (`/mcp`) ve Yapay Zekâ İstemci Bağlantısı

Uygulama, resmi `ModelContextProtocol.AspNetCore` SDK'sı ile Streamable HTTP üzerinden `/mcp` adresinde bir **Model Context Protocol (MCP)** sunucusu yayınlar.

- **Kimlik Doğrulama:** `/mcp` ucu yalnızca `Authorization: Bearer <TOKEN>` başlığı ile erişime açıktır (çerezle veya anahtarsız isteklerde `401 Unauthorized` döner).
- **Anahtar Güvenliği:** Kullanıcılar giriş yaptıktan sonra üst menüdeki **MCP Erişimi** (`/Profil/McpErisimi`) sayfasından kişisel erişim anahtarı üretebilir ve istedikleri zaman iptal edebilir. Düz anahtar yalnızca oluşturulduğu anda **bir kez** gösterilir; veritabanında yalnızca **SHA-256 özeti** tutulur.
- **Veri İzolasyonu:** Tüm MCP araçları mevcut `Services/` katmanını ve `ICurrentUserService` servisini kullanır; araçlar yalnızca anahtarın sahibi olan kullanıcının hayvanlarına, aşı takvimine ve randevularına erişir.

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
4. Inspector arayüzünde taşıma türünü **Streamable HTTP**, URL alanını `http://localhost:5028/mcp` (varsayılan `dotnet run` portu), özel başlık (Header) alanını `Authorization: Bearer <TOKEN>` olarak girip **Connect** deyin; 6 aracın tamamını canlı test edebilirsiniz.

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

