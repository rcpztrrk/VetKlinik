# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** B241210560
- **Ad Soyad:** Recep Öztürk
- **Ders Grubu:** 1A
- **GitHub:** https://github.com/rcpztrrk/VetKlinik

## Proje Hakkında

Web Programlama dersi proje ödevi. ASP.NET Core MVC ile bir veteriner kliniği için randevu ve hasta takip sistemi. Klinikte verilen hizmetler, veteriner hekimler, evcil hayvanlar, aşı kayıtları ve randevular yönetiliyor. Hayvan sahipleri siteye üye olup kendi hayvanlarını ekleyebiliyor ve randevu alabiliyor. Ayrıca sistemin bazı işlevleri bir MCP sunucusu üzerinden yapay zekâ asistanına araç olarak sunulacak.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10), C#
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity (üyelik ve roller)
- SQLite
- Bootstrap 5, jQuery Validation
- MCP C# SDK (planlanan)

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

## Yapılanlar

- [x] Proje iskeleti, veri modeli ve ilk migration
- [x] Üyelik, 3 rol ve başlangıç verileri (admin hesabı, klinik, örnek hizmetler)
- [x] Hizmetler: listeleme herkese açık, ekleme/düzenleme/silme sadece Admin
- [x] Veterinerler: hekim ekleme, hekime giriş hesabı açma, verebildiği hizmetler, mesai saati kontrolü
- [x] Evcil hayvanlar: üye kendi hayvanlarını ekler/düzenler/siler, başka üyenin kaydına adres çubuğundan id değiştirerek erişemez (404 döner)
- [x] Aşı kayıtları: kaydı Admin ve Veteriner girer, üye sadece kendi hayvanının aşılarını görür
- [x] Randevu: uygun saatlerin listelenmesi, hekim mesaisi ve hizmet süresine göre çakışma kontrolü, hekim/admin onayı veya reddi, muayene notu. Kurallar `Servisler/RandevuServisi.cs` içinde
- [ ] REST API (DTO, LINQ ile filtreleme)
- [ ] MCP sunucusu
- [ ] Ekran görüntüleri

## Çalıştırma

```
cd VetKlinik
dotnet run
```

Veritabanı (`app.db`) ilk çalıştırmada otomatik oluşturulur.
