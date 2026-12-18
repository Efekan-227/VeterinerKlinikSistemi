# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (PatiKlinik)

- **Öğrenci Numarası:** B241200035
- **Adı Soyadı:** Efekan Ocak
- **Ders Grubu:** A Grubu (Bireysel)
- **GitHub Bağlantısı:** https://github.com/Efekan-227/VeterinerKlinikSistemi

---

## 1. Proje Hakkında

**PatiKlinik**, Web Programlama dersi (2026-2027 Güz Dönemi) kapsamında **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen kapsamlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistem; birden fazla veteriner kliniğinin çalışma saatlerini ve sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve haftalık müsaitliklerini, hayvan sahiplerinin evcil hayvanlarını ve aşı geçmişlerini, ayrıca hizmet süresine duyarlı çakışma kontrollü randevu süreçlerini yönetir. Uygulama aynı zamanda iş kurallarını tek bir servis katmanında toplayarak hem **REST API** hem de **MCP (Model Context Protocol)** sunucusu üzerinden yapay zekâ asistanlarına sunar.

### Temel Özellikler ve Roller
- **Admin (`b241200035@sakarya.edu.tr` / `sau`):** Klinik, hizmet, veteriner ve veteriner hesapları/müsaitlikleri CRUD; tüm randevuları ve sistem raporlarını görüntüleme.
- **Veteriner:** Yalnızca kendisinden randevu almış hastaları ve aşı geçmişlerini görüntüleme; kendi randevularını onaylama/reddetme, muayene notu girme ve kendi kliniğine ait REST API raporlarını izleme.
- **Üye (Hayvan Sahibi):** Kayıt olma, birden fazla evcil hayvan (isteğe bağlı fotoğraflı) ve aşı kaydı yönetme, şehir/klinik/hizmet bazlı çakışmasız randevu alma. Başka bir üyenin verisine ID değiştirerek erişmeye karşı IDOR/yetki koruması (`Forbid`) uygulanmıştır.

### Kullanılan Teknolojiler
- **Backend & Web:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** SQL Server, Entity Framework Core (Code First, Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye` rolleri) + MCP Bearer Token (`IDataProtectionProvider`)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (`2.4.1`)
- **Frontend:** Bootstrap 5, Fraunces & Plus Jakarta Sans, HTML5, CSS3, JavaScript, jQuery Validation

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip olur"
    ApplicationUser ||--o| Veteriner : "hesabi"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "calisir"
    Klinik ||--o{ AsiKaydi : "uygular"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "kapsanir"
    Veteriner ||--o{ VeterinerMusaitlik : "calisma saatleri"
    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu alir"
    Hizmet ||--o{ Randevu : "secilir"
    Veteriner ||--o{ Randevu : "muayene eder"

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Sehir
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string ApplicationUserId FK
        string AdSoyad
        string UzmanlikAlanlari
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        decimal Kilo
        string FotografUrl
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        int KlinikId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime BaslangicTarihi
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

---

## 3. REST API Uçları ve Örnek İstek / Cevaplar

Tüm API uçları entity yerine **DTO** döndürür, **LINQ** filtrelemeleri kullanır ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `403`, `404`) üretir.

| Metot | Uç (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?klinikId=&uzmanlik=` | Herkese Açık | Veterinerleri klinik ve uzmanlığa göre filtreler (`200`). |
| `GET` | `/api/uygun-hekimler?hizmetId=&tarih=` | Herkese Açık | Seçilen hizmet ve tarihteki boş saatleri döner (`200` / `400`). |
| `GET` | `/api/evcil-hayvanlar/{id}/asilar` | Giriş Yapmış | Hayvanın geçmiş ve yaklaşan aşılarını döner (`200` / `403` / `404`). |
| `GET` | `/api/raporlar/hizmet-ciro?klinikId=` | Admin, Veteriner | Hizmet türüne göre randevu sayısı ve ciro raporu (`200`). |
| `POST` | `/api/randevular` | Admin, Üye | Çakışma kontrolü ile randevu oluşturur (`201` / `400`). |

### Örnek İstek ve Cevap (`GET /api/raporlar/hizmet-ciro`)

**İstek:**
```http
GET /api/raporlar/hizmet-ciro?klinikId=2 HTTP/1.1
Host: localhost:5050
```

**Cevap (`200 OK`):**
```json
[
  {
    "hizmetId": 3,
    "hizmetAdi": "Kısırlaştırma",
    "klinikAdi": "Orhangazi Patili Dostlar",
    "randevuSayisi": 1,
    "tamamlananSayisi": 1,
    "toplamCiro": 7500.00
  },
  {
    "hizmetId": 2,
    "hizmetAdi": "Genel Muayene",
    "klinikAdi": "Orhangazi Patili Dostlar",
    "randevuSayisi": 2,
    "tamamlananSayisi": 2,
    "toplamCiro": 4000.00
  }
]
```

### Örnek İstek ve Cevap (`GET /api/uygun-hekimler`)

**İstek:**
```http
GET /api/uygun-hekimler?hizmetId=2&tarih=2026-12-19 HTTP/1.1
Host: localhost:5050
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinerId": 2,
    "veterinerAdSoyad": "Aynur Salmaşur",
    "uzmanlikAlanlari": "Kedi ve Köpekler",
    "klinikAdi": "Orhangazi Patili Dostlar",
    "uygunSaatler": ["11:00", "11:30", "12:00", "12:30", "13:00", "13:30", "14:00", "14:30"]
  }
]
```

---

## 4. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol) Sunucusu

Uygulama `ModelContextProtocol.AspNetCore` paketi ile `/mcp` adresinde Streamable HTTP MCP sunucusu barındırır. `/mcp` ucu yetkilendirme ile (`Identity` çerezi veya `/Account/McpToken` sayfasından alınan kişisel `Bearer` token) korunur ve tüm araçlar MVC/REST API ile **aynı servis katmanını** kullanır.

### Sunulan MCP Araçları
1. **`uygun_saatler(hizmetId, tarih)`**: Seçilen hizmet ve tarih için müsait hekimleri ve boş saatleri listeler.
2. **`asi_takvimi(hayvanAdi)`**: Yalnızca giriş yapmış kullanıcının kendi evcil hayvanının geçmiş ve yaklaşan aşılarını döner.
3. **`randevu_olustur(evcilHayvanId, hizmetId, veterinerId, tarihSaat)`** *(Veri yazan araç)*: `"Bekliyor"` durumunda randevu oluşturur; hekim müsaitliği veya başka randevu ile çakışma varsa nedenini açıklar.
4. **`hizmetler_ve_hayvanlarim()`**: Kullanıcının kendi evcil hayvanlarını ve klinik hizmetlerini ID bilgileriyle listeler.

### MCP Inspector Test Ekran Görüntüleri

![MCP Inspector asi_takvimi Çağrısı](docs/images/mcp-asi-takvimi.png)

![MCP Inspector hizmetler_ve_hayvanlarim Çağrısı](docs/images/mcp-hizmetler-hayvanlar.png)

---

## 5. Uygulama Ekran Görüntüleri

### Ana Sayfa (Üye ve Admin Görünümü)
![Üye Ana Sayfa](docs/images/uye-anasayfa.jpg)

![Admin Ana Sayfa ve Yönetim Menüsü](docs/images/admin-anasayfa.jpg)

### Evcil Hayvanlar ve Aşı Kayıtları
![Üye Evcil Hayvanlarım](docs/images/uye-hayvanlarim.jpg)

![Veteriner Hastalarım](docs/images/vet-hastalarim.png)

![Aşı Kayıtları](docs/images/asi-kayitlari.png)

### Randevular ve Klinik Raporları (REST API)
![Üye Randevularım](docs/images/uye-randevular.png)

![Veteriner Randevu Yönetimi](docs/images/vet-randevular.png)

![Raporlar ve REST API Sorguları](docs/images/raporlar-api.png)

---

## 6. Kurulum ve Çalıştırma

```powershell
# Veritabanını oluştur / güncelle
dotnet ef database update --project VeterinerKlinik.Web

# Uygulamayı çalıştır
dotnet run --project VeterinerKlinik.Web
```
Uygulama ilk açılışta `Admin`, `Veteriner`, `Uye` rollerini ve `b241200035@sakarya.edu.tr` (şifre: `sau`) Admin hesabını otomatik oluşturur.
