# PatiCan Veteriner Kliniği – Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| Öğrenci | Uğur Kaya (B201210073) |
| Ders | Sakarya Üniversitesi, Web Programlama, 2026-2027 Güz, Grup 1-B |
| GitHub | https://github.com/UgurKaya5/VetClinicProje |

## Proje hakkında

PatiCan, bir veteriner kliniği için hazırladığım randevu ve hasta takip uygulaması. Hayvan sahipleri evcil hayvanlarını kaydedip aşılarını takip edebiliyor, hekimlerin boş saatlerine göre randevu alabiliyor. Uygulamada üç rol var:

- **Üye:** Hayvanlarını fotoğrafıyla kaydeder, aşı takvimini görür ve aşı karnesini yazdırabilir. Hekimin boş saatlerinden birini seçerek randevu alır, randevularını ve muayene notlarını görür. Profilini, şifresini ve MCP anahtarlarını yönetir.
- **Veteriner:** Sadece kendine gelen randevuları görür. Randevuları onaylar ya da gerekçe yazarak reddeder. Muayene bittikten sonra tanı ve tedavi notu girerek randevuyu tamamlar. Randevusu olan hayvanların aşı kayıtlarını düzenler.
- **Admin:** Tüm randevuları, hekimleri ve çalışma saatlerini, hizmetleri, uzmanlık alanlarını, üyeleri ve hayvanları yönetir. Hizmetlere göre randevu sayısı ve ciro raporunu görür (`/Admin/Rapor`).

## Kullanılan teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core 10 + SQLite (Code First, migration)
- ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri)
- REST API + OpenAPI/Scalar dokümantasyonu
- `ModelContextProtocol.AspNetCore` ile MCP sunucusu
- Razor, Bootstrap 5, jQuery, `jquery-validation-unobtrusive`
- xUnit ile birim ve entegrasyon testleri

## Nasıl tasarladım

- Bütün iş kuralları `Services` klasöründeki servislerde. MVC sayfaları, API ve MCP araçları aynı servisleri kullanıyor; böylece çakışma ve yetki kontrolü tek bir yerde yazılı.
- API ve MCP veritabanı nesnelerini doğrudan döndürmüyor, `Dtos` klasöründeki sade kayıtları döndürüyor.
- Her üye yalnızca kendi kayıtlarını görebiliyor. Başkasının kaydını açmaya çalışınca 404 dönüyor (tarayıcıda Türkçe bir hata sayfası çıkıyor).
- Randevu çakışma kontrolü hem aynı hekim hem aynı hayvan için yapılıyor. Aynı anda gelen iki istek sırayla işleniyor. Saat doluysa aynı gün içindeki en yakın boş saat öneriliyor.
- Diğer güvenlik önlemleri:
  - formlarda CSRF koruması,
  - 5 hatalı girişte hesabı 5 dakika kilitleme,
  - fotoğraf yüklemede boyut ve dosya türü kontrolü,
  - MCP anahtarlarının veritabanında yalnızca hash olarak saklanması.
- Bir hekim ya da hizmet pasife alınınca, ona ait bekleyen ileri tarihli randevular otomatik reddediliyor.

## Kurulum

Bilgisayarda [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) kurulu olması yeterli. Veritabanı (`vetklinik.db`) ilk çalıştırmada kendiliğinden oluşuyor.

```bash
git clone https://github.com/UgurKaya5/VetClinicProje.git
cd VetClinicProje
dotnet build VetKlinik.sln
dotnet test VetKlinik.sln
dotnet run --project src/VetKlinik.Web
```

Visual Studio kullanıyorsanız `VetKlinik.sln` dosyasını açıp `F5`'e basmanız yeterli. Uygulama `http://localhost:5028` adresinde açılıyor (HTTPS profiliyle `https://localhost:7104`).

## Demo hesapları

Development ortamında ilk çalıştırmada örnek veriler ekleniyor: çalışma saatleri, 6 hizmet, 4 uzmanlık alanı, 3 hekim, 2 üye, 4 hayvan, aşı kayıtları ve farklı durumlarda 7 randevu.

| Rol | Ad Soyad | E-posta | Şifre |
|---|---|---|---|
| Admin | Uğur Kaya | `b201210073@sakarya.edu.tr` | `sau` |
| Veteriner | Dr. Ayşe Kaya | `ayse.kaya@paticanvet.example` | `1234` |
| Veteriner | Dr. Kerem Şahin | `kerem.sahin@paticanvet.example` | `1234` |
| Üye | Zeynep Demir (Pamuk, Tarçın) | `zeynep@paticanvet.example` | `1234` |
| Üye | Mert Yılmaz (Boncuk, Loki) | `mert@paticanvet.example` | `1234` |

Bu hesaplar sadece yerelde denemek için var; depoda gerçek bir şifre ya da anahtar yok.

## Veritabanı

Randevu tablosu hayvan, hekim ve hizmete bağlı. Bu kayıtlardan birine bağlı randevu varsa o kayıt silinemiyor. Randevu oluşturulurken hizmetin süresi ve ücreti randevuya kopyalanıyor; böylece sonradan fiyat değişse bile eski raporlar bozulmuyor.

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

| Tablo | Ne tutuyor |
|---|---|
| `AppUser` | Kullanıcılar (ad soyad, telefon, rol) |
| `CalismaSaati` | Kliniğin günlük açılış/kapanış saatleri |
| `Hizmet` | Hizmetler, süreleri ve ücretleri |
| `UzmanlikAlani` | Hekim uzmanlık alanları |
| `Veteriner` | Hekim bilgileri, verdiği hizmetler ve uzmanlıkları |
| `Musaitlik` | Hekimin hangi gün hangi saatlerde çalıştığı |
| `EvcilHayvan` | Üyelerin hayvanları |
| `AsiKaydi` | Yapılan aşılar ve sonraki doz tarihi |
| `Randevu` | Randevular ve durumları |
| `MuayeneNotu` | Tamamlanan randevunun tanı ve tedavi notu |
| `McpErisimAnahtari` | Kullanıcıların MCP anahtarları (hash olarak) |

## Ekran görüntüleri

![Ana sayfa](docs/ekranlar/01-anasayfa.png)

![Hekimlerimiz](docs/ekranlar/02-hekimlerimiz.png)

![Aşı takvimi](docs/ekranlar/03-hayvan-asi-takvimi.png)

![Randevu alma](docs/ekranlar/04-randevu-al.png)

![Veteriner paneli](docs/ekranlar/05-veteriner-panel.png)

![Admin randevular](docs/ekranlar/06-admin-randevular.png)

![Admin rapor](docs/ekranlar/07-admin-rapor.png)

![API dokümantasyonu](docs/ekranlar/08-scalar-api.png)

![MCP erişimi](docs/ekranlar/09-mcp-erisimi.png)

## REST API

Giriş yapmadan korumalı bir uca istek atılırsa 401, yetkisi olmayan rol için 403 dönüyor. Geliştirme ortamında API dokümantasyonu `/scalar/v1` adresinde. Hazır istek örnekleri `src/VetKlinik.Web/VetKlinik.Web.http` dosyasında.

| İstek | Kim kullanabilir | Ne yapar |
|---|---|---|
| `GET /api/veterinerler` | Herkes | Aktif hekimleri listeler (uzmanlık ve hizmete göre filtrelenebilir) |
| `GET /api/veterinerler/{id}` | Herkes | Tek hekimin bilgileri |
| `GET /api/musaitlik?hizmetId=&tarih=` | Herkes | Seçilen gün için boş saatler |
| `GET /api/hayvanlar/{id}/asilar` | Giriş yapan | Hayvanın aşı takvimi |
| `GET /api/randevular` | Giriş yapan | Kullanıcının randevuları |
| `GET /api/randevular/{id}` | Giriş yapan | Tek randevu (başkasınınsa 404) |
| `POST /api/randevular` | Üye | Yeni randevu (başarılıysa 201, çakışma varsa 400) |
| `GET /api/raporlar/hizmetler` | Admin | Hizmetlere göre randevu sayısı ve ciro |

Örnek randevu isteği:

```json
{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-21T10:00:00",
  "sahipNotu": "Yıllık rutin kontrol"
}
```

Saat doluysa dönen cevap:

```json
{
  "title": "Randevu oluşturulamadı",
  "status": 400,
  "detail": "Dr. Ayşe Kaya 10:00–10:30 arasında dolu. En yakın boş saat: 10:30"
}
```

## MCP sunucusu

Uygulama `/mcp` adresinde bir MCP sunucusu çalıştırıyor. Böylece Claude Desktop gibi yapay zekâ araçları kullanıcının kendi verilerine erişebiliyor. Erişim için kullanıcı `Profil > MCP Erişimi` sayfasından bir anahtar üretiyor. Anahtar yalnızca bir kez gösteriliyor ve istenince iptal edilebiliyor. Her anahtar sadece sahibinin verilerini görebiliyor.

Araçlar:

| Araç | Ne yapar |
|---|---|
| `hayvanlarim` | Kullanıcının hayvanlarını listeler |
| `hizmetler` | Aktif hizmetleri süre ve ücretiyle verir |
| `uygun_saatler` | Hizmet ve tarihe göre boş saatleri verir |
| `asi_takvimi` | Hayvanın aşı takvimini verir |
| `randevularim` | Kullanıcının randevularını listeler |
| `randevu_olustur` | Yeni randevu oluşturur, saat doluysa en yakın boş saati önerir |

Denemek için:
1. `zeynep@paticanvet.example` / `1234` ile giriş yapıp MCP Erişimi sayfasından bir anahtar üretin.
2. Terminalde `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
3. Bağlantı türü olarak Streamable HTTP seçin, adres olarak `http://localhost:5028/mcp` yazın ve `Authorization: Bearer <ANAHTAR>` başlığını ekleyin.

Claude Desktop için ayar örneği:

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
        "Authorization: Bearer <ANAHTAR>"
      ]
    }
  }
}
```

## Testler

`tests/VetKlinik.Tests` klasöründe 49 test var. Testler randevu çakışmalarını, müsaitlik ve sahiplik kurallarını, API'nin döndürdüğü durum kodlarını, MCP araçlarını ve başkasının kaydına erişim denemelerini kontrol ediyor.

## Klasör yapısı

```text
src/VetKlinik.Web/
  Data/            veritabanı bağlamı, migration'lar, örnek veriler
  Models/Entities/ veritabanı sınıfları
  Services/        iş kuralları
  Dtos/            API ve MCP'nin döndürdüğü veri tipleri
  Controllers/     MVC ve API controller'ları
  Areas/Admin/     admin paneli
  Mcp/             MCP araçları
  Security/        MCP anahtar doğrulaması
  ViewModels/      form modelleri
  Views/           sayfalar
  wwwroot/         CSS ve JavaScript
tests/VetKlinik.Tests/  testler
```
