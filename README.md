# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** B241200035
- **Adı Soyadı:** Efekan Ocak
- **Ders Grubu:** Bireysel
- **GitHub Bağlantısı:** https://github.com/Efekan-227/VeterinerKlinikSistemi

## Proje Hakkında

Bu proje, Web Programlama dersi (2026-2027 Güz Dönemi) kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerini, evcil hayvanların muayene ve aşı geçmişini ve çakışma kontrollü randevu süreçlerini yönetmek üzere tasarlanmıştır. Uygulama ayrıca kendi işlevlerini yapay zekâ asistanlarının çağırabileceği araçlar olarak sunan bir **MCP (Model Context Protocol)** sunucusu ve LINQ tabanlı bir **REST API** katmanı içerecektir.

## Kullanılacak Teknolojiler

- **Backend & Web:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** Entity Framework Core (Code First, Migration), LINQ, SQL Server / PostgreSQL / SQLite
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Admin, Veteriner, Üye rolleri)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Proje Yapısı

- `VeterinerKlinik.Web/` — ASP.NET Core MVC web uygulaması
