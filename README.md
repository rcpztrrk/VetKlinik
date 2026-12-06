# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210560
- **Ad Soyad:** Recep Öztürk
- **Ders Grubu:** 1A
- **GitHub:** https://github.com/rcpztrrk/VetKlinik

## Proje Hakkında

Web Programlama dersi proje ödevi. ASP.NET Core MVC ile bir veteriner kliniği için randevu ve hasta takip sistemi. Klinikte verilen hizmetler, veteriner hekimler, evcil hayvanlar, aşı kayıtları ve randevular yönetiliyor. Hayvan sahipleri siteye üye olup kendi hayvanlarını ekleyebiliyor ve randevu alabiliyor. Ayrıca sistemin bazı işlevleri bir MCP sunucusu üzerinden yapay zekâ asistanına araç olarak sunuluyor.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (üyelik ve roller)
- SQLite
- Bootstrap 5, jQuery Validation
- MCP C# SDK (`ModelContextProtocol.AspNetCore`)

## Roller

| Rol | Yetkiler |
|---|---|
| **Admin** | Hizmetleri ve hekimleri yönetir, tüm evcil hayvanları görür |
| **Veteriner** | Kendisine gelen randevuları onaylar/reddeder, muayene notu ve aşı kaydı girer |
| **Üye** | Kendi evcil hayvanlarını ekler, randevu alır, sadece kendi kayıtlarını görür |

Admin hesabı uygulama ilk açıldığında otomatik oluşturulur: `b241210560@sakarya.edu.tr` / `sau`

## Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "randevuları"
    HIZMET ||--o{ RANDEVU : "hangi hizmet"
    VETERINER }o--o{ HIZMET : "verebildiği hizmetler"

    KLINIK {
        int Id
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET {
        int Id
        string Ad
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id
        string AdSoyad
        string Uzmanlik
        time BaslangicSaati
        time BitisSaati
        string KullaniciId
    }
    KULLANICI {
        string Id
        string Email
    }
    EVCIL_HAYVAN {
        int Id
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string SahipId
    }
    ASI_KAYDI {
        int Id
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
        int EvcilHayvanId
    }
    RANDEVU {
        int Id
        datetime Tarih
        enum Durum
        decimal Ucret
        int SureDakika
        string MuayeneNotu
        int EvcilHayvanId
        int HizmetId
        int VeterinerId
    }
```

Notlar:
- Sistem tek klinik üzerinden çalışıyor, `Klinik` tablosunda tek satır var.
- Veteriner ile Hizmet arasında çoka çok ilişki var (`VeterinerHizmet` ara tablosu).
- Randevuda ücret ve süre, randevu alındığı andaki değerleriyle saklanıyor. Hizmetin fiyatı sonradan değişirse eski randevular etkilenmiyor.
- Randevusu olan hizmet, hekim veya hayvan silinemiyor. Hayvan silinince aşı kayıtları da siliniyor.
- Randevu durumu: Bekliyor → Onaylandı / Reddedildi → Tamamlandı

## REST API

API veritabanı nesnelerini değil DTO döndürür (`Dtos` klasörü). Randevu uçları için siteye giriş yapmış olmak gerekir (oturum çerezi). Randevu kuralları web sayfalarıyla aynı servisten (`RandevuServisi`) gelir.

| Metot | Adres | Açıklama | Yetki |
|---|---|---|---|
| GET | `/api/hizmetler?maxUcret=&maxSure=` | Hizmetler, ücret ve süreye göre filtreli | Herkes |
| GET | `/api/hizmetler/{id}` | Tek hizmet | Herkes |
| GET | `/api/veterinerler?hizmetId=&uzmanlik=` | Hekimler, hizmet ve uzmanlığa göre filtreli | Herkes |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | O gün, seçilen hizmet için boş saati olan hekimler | Herkes |
| GET | `/api/veterinerler/{id}/uygun-saatler?hizmetId=&tarih=` | Hekimin o gün boş olduğu saatler | Herkes |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | Kullanıcının görebildiği randevular, filtreli | Giriş yapmış |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş yapmış |
| POST | `/api/randevular` | Yeni randevu talebi | Üye |
| GET | `/api/raporlar/hizmetler` | Hizmetlere göre randevu sayısı ve ciro | Admin |
| GET | `/api/hayvanlar/{id}/asilar` | Hayvanın aşı geçmişi ve yaklaşan aşıları | Giriş yapmış |
| POST | `/api/giris` | E-posta ve şifreyle token alma (MCP için) | Herkes |

HTTP kodları: 200 başarılı, 201 oluşturuldu, 400 hatalı istek, 401 giriş yapılmamış, 403 yetki yok, 404 bulunamadı.

**Örnek 1:** `GET /api/hizmetler?maxUcret=600&maxSure=20` → `200 OK`

```json
[
  { "id": 2, "ad": "Aşı Uygulaması", "sureDakika": 15, "ucret": 350.0 },
  { "id": 1, "ad": "Genel Muayene", "sureDakika": 20, "ucret": 500.0 }
]
```

**Örnek 2:** `POST /api/randevular`

```json
{ "evcilHayvanId": 2, "hizmetId": 1, "veterinerId": 1, "tarih": "2026-12-03T11:00:00" }
```

Cevap: `201 Created`

```json
{
  "id": 3,
  "tarih": "2026-12-03T11:00:00",
  "sureDakika": 20,
  "ucret": 500.0,
  "durum": "Bekliyor",
  "muayeneNotu": null,
  "hayvan": "Boncuk",
  "hizmet": "Genel Muayene",
  "hekim": "Ayşe Yılmaz"
}
```

Aynı saat tekrar istenirse: `400 Bad Request`

```json
{ "hata": "Seçilen saat hekimin başka bir randevusuyla çakışıyor." }
```

## MCP Sunucusu

Adres: `/mcp`. Araçlar `Mcp/KlinikAraclari.cs` dosyasında. Web sayfaları ve REST API ile aynı servisleri kullanıyorlar.

| Araç | Parametreler | Ne yapar |
|---|---|---|
| `hizmetleri_listele` | - | Hizmetleri süre ve ücretleriyle listeler |
| `uygun_saatler` | hizmetId, tarih | O gün boş olan hekimleri ve saatlerini listeler |
| `asi_takvimi` | hayvanAdi | Hayvanın geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur` | hayvanAdi, hizmetId, hekimId, tarihSaat | "Bekliyor" durumunda randevu oluşturur, olmuyorsa nedenini söyler |

**Yetkilendirme:** MCP ucuna token olmadan bağlanılamaz (401). Token `POST /api/giris` ile alınır ve isteğin başlığında gönderilir:

```
Authorization: Bearer <accessToken>
```

Kullanıcının kim olduğu token'dan okunur, asistan bunu parametre olarak veremez. Bu yüzden başka bir üyenin hayvanı sorulunca sonuç boş gelir.

**MCP Inspector ile deneme:** Streamable HTTP ile `http://localhost:5228/mcp` adresine `Authorization: Bearer <token>` başlığıyla bağlanıldı, `asi_takvimi` aracı `hayvanAdi = benekli` ile çağrıldı. Kuduz aşısı hem yapılan aşılarda (`gecmis`) hem de sonraki doz tarihi henüz gelmediği için yaklaşan aşılarda (`yaklasan`) görünüyor.

![MCP Inspector](docs/ekran/10_mcp_inspector.png)

## Ekran Görüntüleri

**Ana sayfa:** klinik bilgileri ve hizmetler

![Ana sayfa](docs/ekran/01_ana_sayfa.png)

**Evcil hayvanlarım:** üye sadece kendi hayvanlarını görür

![Evcil hayvanlar](docs/ekran/02_evcil_hayvanlar.png)

**Randevu alma:** hizmet seçilince o hizmeti veren hekimler, hekim ve tarih seçilince boş saatler gelir

![Randevu al](docs/ekran/03_randevu_al.png)

**Randevularım:** bekleyen randevu düzenlenebilir veya silinebilir

![Randevularım](docs/ekran/04_randevularim.png)

**Admin paneli:** özet sayılar, onay bekleyen randevular, hizmetlere göre randevu ve ciro

![Admin paneli](docs/ekran/05_admin_paneli.png)

**Randevu onayı:** admin veya hekim bekleyen randevuyu onaylar ya da reddeder

![Randevu onay](docs/ekran/06_randevu_onay.png)

**Muayene notu:** onaylanan randevuya not girilince randevu tamamlanır

![Muayene notu](docs/ekran/07_muayene_notu.png)

**Aşı kayıtları:** hayvanın aşıları ve sonraki doz tarihi

![Aşı kayıtları](docs/ekran/08_asi_kayitlari.png)

**REST API:** `GET /api/hizmetler` cevabı

![API hizmetler](docs/ekran/09_api_hizmetler.png)

## Yapılanlar

- [x] Proje iskeleti, veri modeli ve ilk migration
- [x] Üyelik, 3 rol ve başlangıç verileri (admin hesabı, klinik, örnek hizmetler)
- [x] Hizmetler: listeleme herkese açık, ekleme/düzenleme/silme sadece Admin
- [x] Veterinerler: hekim ekleme, hekime giriş hesabı açma, verebildiği hizmetler, mesai saati kontrolü
- [x] Evcil hayvanlar: üye kendi hayvanlarını ekler/düzenler/siler, başka üyenin kaydına adres çubuğundan id değiştirerek erişemez (404 döner)
- [x] Aşı kayıtları: kaydı Admin ve Veteriner girer, üye sadece kendi hayvanının aşılarını görür
- [x] Randevu: uygun saatlerin listelenmesi, hekim mesaisi ve hizmet süresine göre çakışma kontrolü, bekleyen randevuyu düzenleme ve silme, hekim/admin onayı veya reddi, muayene notu. Kurallar `Servisler/RandevuServisi.cs` içinde
- [x] REST API: DTO, LINQ ile filtreleme, uygun HTTP kodları
- [x] MCP sunucusu: 4 araç, token ile giriş, kullanıcı sadece kendi verisine ulaşır
- [x] Admin paneli: özet sayılar, bekleyen randevular, hizmetlere göre randevu ve ciro raporu, klinik bilgisi ve çalışma saatleri düzenleme
- [x] Ekran görüntüleri
- [x] MCP istemcisinden araç çağrısı ekran görüntüsü

## Çalıştırma

```
cd VetKlinik
dotnet run
```

Veritabanı (`app.db`) ilk çalıştırmada otomatik oluşturulur.
