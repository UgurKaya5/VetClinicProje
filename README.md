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
