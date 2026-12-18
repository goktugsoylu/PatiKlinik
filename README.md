# PatiKlinik – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210386
- **Ad Soyad:** Göktuğ Soylu
- **Ders Grubu:** 2A
- **GitHub Deposu:** https://github.com/goktugsoylu/PatiKlinik

---

## 1. Proje Hakkında

PatiKlinik, ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir veteriner kliniği randevu, hasta ve aşı takip sistemidir. Uygulama üzerinden klinik bilgileri, sunulan hizmetler (süre ve ücret), veteriner hekimlerin uzmanlık alanları ile haftalık müsaitlik saatleri yönetilebilir. Hayvan sahipleri sisteme üye olarak birden fazla evcil hayvan kaydedebilir, aşı takvimlerini takip edebilir ve uygun hekim/saat aralıklarına randevu oluşturabilir.

Sistem, iş kurallarını tek bir servis katmanında (`IRandevuServisi`) toplar; MVC arayüzü, REST API ve MCP (Model Context Protocol) sunucusu aynı servis katmanını kullanarak çakışma ve müsaitlik kontrollerini gerçekleştirir.

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First & Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Rol bazlı yetkilendirme: `Admin`, `Veteriner`, `Uye` ve IDOR koruması)
- **Veritabanı:** SQL Server (LocalDB)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (Streamable HTTP MCP Sunucusu)

### Varsayılan Giriş Bilgileri
- **Admin:** `b241210386@sakarya.edu.tr` / `sau`

---

## 2. Veritabanı Modeli (ER Diyagramı)

Veritabanı, Entity Framework Core Code First yaklaşımıyla tasarlanmıştır. Temel varlıklar ve aralarındaki ilişkiler aşağıdaki gibidir:

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahiptir"
    Kullanici ||--o| Veteriner : "hesap"
    EvcilHayvan ||--o{ AsiKaydi : "asi_gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevu_alir"
    Veteriner ||--o{ VeterinerMusaitlik : "calisma_saatleri"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "eslesir"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "kapsar"

    KlinikBilgisi {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }

    Kullanici {
        string Id PK
        string AdSoyad
        string Email
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }

    Veteriner {
        int Id PK
        string KullaniciId FK
        string AdSoyad
        string UzmanlikAlani
        bool AktifMi
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }

    VeterinerHizmet {
        int VeterinerId FK
        int HizmetId FK
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime RandevuTarihi
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }
```

---

## 3. Uygulama Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](docs/images/anasayfa.png)

### Admin Paneli
![Admin Paneli](docs/images/admin-panel.png)

### Admin Randevu Yönetimi (Onay / Red)
![Admin Randevu Yönetimi](docs/images/admin-randevular.png)

### Yeni Randevu Alma ve Hekim Müsaitlik Görüntüleme
![Yeni Randevu Al](docs/images/randevu-al.png)

### Evcil Hayvan ve Aşı Takibi
![Hayvanlar ve Aşılar](docs/images/hayvanlar-asilar.png)

---

## 4. REST API Uçları ve Örnek İstek/Cevap

REST API, doğrudan veritabanı varlıkları (Entity) yerine `Models/Dto/KlinikApiDto.cs` içinde tanımlanan DTO sınıflarını döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `403`, `404`) kullanır.

| Metot | Uç (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/veterinerler` | Herkese Açık | Aktif veterinerleri uzmanlık, hizmet ve gün parametreleriyle LINQ üzerinden filtreler. |
| `GET` | `/api/klinik/hizmetler` | Herkese Açık | Hizmetleri `minUcret`, `maxUcret` ve `maxSure` parametreleriyle filtreler. |
| `GET` | `/api/klinik/randevular` | `[Authorize]` | Oturum açan kullanıcının rolüne göre randevuları tarih ve durum bazlı listeler. |
| `GET` | `/api/klinik/randevular/{id}` | `[Authorize]` | Tekil randevu detayını döner (yetkisiz erişimde `403`, yoksa `404`). |
| `POST` | `/api/klinik/randevular` | `[Authorize]` | `IRandevuServisi` üzerinden çakışma kontrolü yaparak yeni randevu oluşturur (`201 Created`). |
| `GET` | `/api/klinik/yaklasan-asilar?gun=30` | `[Authorize]` | Kullanıcının hayvanları için belirtilen gün aralığındaki yaklaşan aşıları getirir. |

### Örnek İstek ve Cevap (`200 OK`)

**İstek:**
```http
GET /api/klinik/veterinerler HTTP/1.1
Host: localhost:7261
```

**Cevap (`200 OK`):**
```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Elif Yılmaz",
    "uzmanlikAlani": "Küçük Hayvan & Dahiliye",
    "hizmetler": [
      {
        "id": 1,
        "ad": "Genel Muayene",
        "aciklama": null,
        "sureDakika": 30,
        "ucret": 600.00
      }
    ],
    "musaitlikler": [
      {
        "gun": "Monday",
        "baslangic": "09:00",
        "bitis": "17:00"
      },
      {
        "gun": "Friday",
        "baslangic": "09:00",
        "bitis": "17:00"
      }
    ]
  }
]
```

![REST API Veterinerler](docs/images/api-veterinerler.png)

### Örnek Hata Cevabı (`404 Not Found`)

**İstek:**
```http
GET /api/klinik/randevular/99999 HTTP/1.1
Host: localhost:7261
```

**Cevap (`404 Not Found`):**
```json
{
  "hata": "99999 numaralı randevu bulunamadı."
}
```

![REST API 404](docs/images/api-404.png)

---

## 5. MCP (Model Context Protocol) Entegrasyonu

Uygulama, `/mcp` ucu üzerinden Streamable HTTP protokolüyle çalışan ve `[Authorize]` ile korunan bir MCP sunucusu barındırır. Tüm araçlar oturum açmış kullanıcının kimliğini doğrular ve yalnızca kendi verilerine erişmesini sağlar.

### Sunulan MCP Araçları
1. **`uygun_saatler`** *(Okuma)*: Seçilen hizmet ve tarih için uygun veteriner hekimleri ve boş saat aralıklarını listeler.
2. **`asi_takvimi`** *(Okuma)*: Kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döndürür.
3. **`randevu_ozeti`** *(Okuma)*: Kullanıcının mevcut randevularını durum ve muayene notlarıyla birlikte getirir.
4. **`randevu_olustur`** *(Yazma)*: `IRandevuServisi` üzerinden çakışma ve müsaitlik kurallarını denetleyerek `Bekliyor` durumunda yeni randevu oluşturur.

### MCP Inspector Üzerinden Araç Çağrısı
![MCP Inspector Çağrısı](docs/images/mcp-cagri.png)

---

## 6. Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone [https://github.com/goktugsoylu/PatiKlinik.git](https://github.com/goktugsoylu/PatiKlinik.git)
   cd PatiKlinik
   ```
2. Veritabanı migration işlemlerini uygulayın:
   ```bash
   dotnet ef database update
   ```
3. Uygulamayı başlatın:
   ```bash
   dotnet run
   ```