# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b241210072
- **Ad Soyad:** Arda Kılıç
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub:** https://github.com/ardaklic27/veteriner-klinigi

## Proje Hakkında
ASP.NET Core MVC (.NET 10) ile geliştirilen bu uygulama, veteriner kliniklerinin hizmetlerini, veteriner hekimleri, evcil hayvanların muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yönetir. Ayrıca kendi işlevlerini yapay zekâ asistanlarına araç olarak sunan bir **MCP sunucusu** ve bu araçları kullanan **site içi bir asistan** (Gemini) içerir.

## Kullanılan Teknolojiler
ASP.NET Core MVC (.NET 10), C#, Entity Framework Core (Code First, Migration, SQLite), LINQ, ASP.NET Core Identity, REST API, ModelContextProtocol.AspNetCore (MCP C# SDK), Google Gemini API, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (jQuery Validation)

## Özellikler
| Gereksinim | Uygulamadaki karşılığı |
|---|---|
| Klinik tanımlama | Admin paneli → Klinikler: ad, adres, telefon, haftalık çalışma saatleri |
| Hizmetler | Admin paneli → Hizmetler: süre (dk) ve ücret (₺) ile CRUD |
| Veteriner yönetimi | Uzmanlık alanları, verebildiği hizmetler, haftalık müsaitlik saatleri, isteğe bağlı giriş hesabı |
| Evcil hayvan | Üye birden fazla hayvan ekler: tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf |
| Aşı kayıtları | Aşı adı, yapıldığı tarih, sonraki doz tarihi; yaklaşan / geciken aşılar renkli gösterilir |
| Randevu | Hayvan → hizmet → hekim → tarih seçilir, yalnızca boş saatler listelenir. Hizmet süresi çakışma hesabına dahildir |
| Onay akışı | Randevu **Bekliyor** durumunda oluşur; Admin ya da ilgili veteriner **onaylar / reddeder** |
| Muayene notu | Veteriner randevu sonrası teşhis, tedavi ve not girer; randevu **Tamamlandı** olur |
| REST API | DTO döndüren, LINQ ile filtreleyen uçlar, doğru HTTP kodları (200, 201, 204, 400, 401, 403, 404, 409) |
| MCP sunucusu | `uygun_saatler`, `asi_takvimi`, `randevu_olustur` araçları, rol bazlı yetki |
| Yapay zekâ asistanı | Site içinde sohbet sayfası: Gemini, MCP araçlarını kullanıcının kendi yetkisiyle çağırır |
| Doğrulama | Hem istemci (jQuery Validation, HTML5) hem sunucu (DataAnnotations, `IValidatableObject`, servis kuralları) |

## Roller
| Rol | Yapabildikleri |
|---|---|
| **Admin** | Klinik, hizmet, veteriner, uzmanlık CRUD; bütün randevuları ve hasta kayıtlarını görür, onaylar / reddeder, gerekirse randevuyu siler; ciro raporu |
| **Veteriner** | Yalnızca kendi randevularını görür, onaylar / reddeder, muayene notu girer; hasta kayıtlarını ve aşıları görür |
| **Üye** (hayvan sahibi) | Kendi hayvanları ve aşı kayıtları, randevu alma / iptal, asistan ile randevu talebi |

Yetki kontrolü servis katmanındadır: bir üye adres çubuğunda id değiştirse bile başka bir üyenin hayvanını veya randevusunu göremez (404 döner).

## Mimari
```
Tarayıcı (MVC sayfaları)   ─┐
REST API (/api/...)         ├──► Servis katmanı (Services/) ──► EF Core ──► SQLite
MCP sunucusu (/mcp)         ─┘        iş kuralları tek yerde
   ▲
   └── Site içi asistan (/Asistan): Gemini ◄──► MCP istemcisi ──► /mcp
```
MVC controller'ları, REST API ve MCP araçları **aynı servisleri** çağırır (çakışma kontrolü, sahiplik, rol kuralları tek yerde yazılıdır).

## Veritabanı (ER Diyagramı)
```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibi"
    ApplicationUser |o--o| Veteriner : "giriş hesabı"
    Klinik ||--o{ CalismaSaati : "çalışma saatleri"
    Klinik ||--o{ Hizmet : "sunar"
    Klinik ||--o{ Veteriner : "çalışır"
    Veteriner }o--o{ Uzmanlik : "uzmanlık alanları"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner ||--o{ VeterinerMusaitlik : "müsaitlik"
    EvcilHayvan ||--o{ AsiKaydi : "aşılar"
    EvcilHayvan ||--o{ Randevu : ""
    Veteriner ||--o{ Randevu : ""
    Hizmet ||--o{ Randevu : ""
    Randevu ||--o| MuayeneNotu : "muayene notu"

    ApplicationUser {
        string Id PK
        string AdSoyad
        string Email
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    CalismaSaati {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly Acilis
        TimeOnly Kapanis
        bool KapaliMi
    }
    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
    }
    Uzmanlik {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        int KlinikId FK
        string KullaniciId FK
        string AdSoyad
        string Telefon
    }
    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly Baslangic
        TimeOnly Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        int SureDakika
        decimal Ucret
        RandevuDurumu Durum
        string SahipNotu
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
        string Notlar
    }
```
Randevu durumları: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `IptalEdildi`. Randevuya süre ve ücret, oluşturulduğu andaki hizmetten kopyalanır (hizmet fiyatı sonradan değişse de eski randevu değişmez).

## Kurulum ve Çalıştırma
Gerekenler: .NET 10 SDK, (MCP Inspector için) Node.js.
```bash
git clone https://github.com/ardaklic27/veteriner-klinigi.git
cd veteriner-klinigi/VeterinerKlinigi
dotnet tool install --global dotnet-ef   # bir kez
dotnet run
```
Uygulama http://localhost:5172 adresinde açılır. Veritabanı (`veteriner.db`) ilk çalıştırmada migration'larla oluşturulur, roller ve admin hesabı otomatik eklenir.

Asistan için ücretsiz Gemini API anahtarı (https://aistudio.google.com/apikey) **depoya yazılmaz**, user-secrets ile verilir:
```bash
dotnet user-secrets set "Gemini:ApiKey" "ANAHTARINIZ"
```

### Test hesapları
| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241210072@sakarya.edu.tr | sau |
| Veteriner | Admin panelinden veteriner eklerken "Giriş E-postası" ve şifre verilerek oluşturulur | |
| Üye | Kayıt Ol sayfasından | |

## Ekran Görüntüleri
| | |
|---|---|
| ![Ana sayfa](docs/ekran/01-ana-sayfa.png) Ana sayfa | ![Kayıt formu doğrulama](docs/ekran/02-dogrulama.png) İstemci tarafı doğrulama |
| ![Admin paneli](docs/ekran/03-admin-paneli.png) Admin paneli | ![Veteriner müsaitlik](docs/ekran/04-musaitlik.png) Veteriner müsaitlik saatleri |
| ![Evcil hayvan detay](docs/ekran/05-hayvan-detay.png) Evcil hayvan ve aşı kayıtları | ![Randevu al](docs/ekran/06-randevu-al.png) Randevu alma (boş saatler) |
| ![Randevu onay](docs/ekran/07-randevu-onay.png) Veteriner: onay ve muayene notu | ![Asistan](docs/ekran/08-asistan.png) Site içi yapay zekâ asistanı |
| ![MCP Inspector](docs/ekran/09-mcp-inspector.png) MCP Inspector ile araç testi | |

## REST API
API'ye tarayıcı oturumu (çerez) ya da `/api/hesap/token` ile alınan Bearer anahtarı ile erişilir. Hatalar `ProblemDetails` (JSON) olarak döner.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| POST | `/api/hesap/giris` | herkes | Çerezle giriş, 200 / 401 |
| POST | `/api/hesap/token` | herkes | Bearer anahtarı (MCP istemcileri için) |
| GET | `/api/hesap/ben` | giriş | Giriş yapan kullanıcı |
| GET | `/api/veterinerler?klinikId=&uzmanlikId=&hizmetId=&ad=` | herkes | Hekim listesi (LINQ filtreleri) |
| GET | `/api/veterinerler/{id}` | herkes | Tek hekim, yoksa 404 |
| GET | `/api/veterinerler/uygun?tarih=&hizmetId=` | herkes | O gün o hizmet için boş hekimler ve saatler |
| GET | `/api/veterinerler/{id}/uygun-saatler?tarih=&hizmetId=` | herkes | Bir hekimin boş saatleri |
| GET | `/api/hizmetler` | herkes | Hizmetler |
| GET | `/api/evcilhayvanlar` | giriş | Hayvanlar (üye: yalnızca kendi) |
| GET | `/api/evcilhayvanlar/asi-takvimi?gun=30` | giriş | Geciken ve yaklaşan aşılar |
| GET | `/api/randevular` | giriş | Randevular (role göre süzülür) |
| GET | `/api/randevular/{id}` | giriş | Tek randevu, başkasınınsa 404 |
| POST | `/api/randevular` | Üye | Randevu talebi, 201 / 400 / 409 (çakışma) |
| POST | `/api/randevular/{id}/onayla` · `/reddet` | Admin, Veteriner | Onay akışı |
| POST | `/api/randevular/{id}/iptal` | Üye | İptal |
| GET | `/api/raporlar/ciro?baslangic=&bitis=` | Admin | Hizmet bazlı randevu sayısı ve ciro |

Örnekler:
```bash
# Belirli bir tarihte, seçilen hizmet için uygun hekimler (200)
curl "http://localhost:5172/api/veterinerler/uygun?tarih=2026-12-22&hizmetId=2"
[{"veterinerId":1,"adSoyad":"Ayşe Yılmaz","bosSaatSayisi":32,"saatler":["09:00","09:15","09:30", ...]}]

# Zorunlu parametre eksik (400)
curl "http://localhost:5172/api/veterinerler/uygun?hizmetId=2"
{"title":"One or more validation errors occurred.","status":400,"errors":{"tarih":["tarih zorunludur, ör. 2026-12-16"]}}

# Olmayan kayıt (404)
curl -i http://localhost:5172/api/veterinerler/99

# Giriş yapıp aşı takvimi
curl -c cerez.txt -H "Content-Type: application/json" -d '{"email":"b241210072@sakarya.edu.tr","sifre":"sau"}' http://localhost:5172/api/hesap/giris
curl -b cerez.txt "http://localhost:5172/api/evcilhayvanlar/asi-takvimi?gun=60"
[{"evcilHayvanId":1,"evcilHayvan":"Pamuk","asiAdi":"Kuduz","sonYapildigiTarih":"2026-01-10","sonrakiDozTarihi":"2027-01-10","kalanGun":24,"gecikti":false,"durum":"24 gün kaldı"}]
```

## MCP Sunucusu
Adres: `http://localhost:5172/mcp` (Streamable HTTP). Kimlik: `POST /api/hesap/token` ile alınan anahtar `Authorization: Bearer <anahtar>` başlığında gönderilir. Yetkisi olmayan kullanıcı aracı listede görmez.

| Araç | Kim çağırabilir | Parametreler | Ne yapar |
|---|---|---|---|
| `uygun_saatler` | herkes | `tarih` (yyyy-MM-dd), `hizmetId`, `veterinerId` (isteğe bağlı) | Boş hekimler ve saatleri listeler |
| `asi_takvimi` | giriş yapan | `gun` (varsayılan 30), `evcilHayvanId` (isteğe bağlı) | Geciken ve yaklaşan aşılar; üye yalnızca kendi hayvanlarını görür |
| `randevu_olustur` | Üye | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarih`, `saat` (HH:mm), `sahipNotu` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

MCP Inspector ile test:
```bash
npx @modelcontextprotocol/inspector
# Transport: Streamable HTTP, URL: http://localhost:5172/mcp
# Settings → Custom Headers → Authorization: Bearer <anahtar>
```

## Site İçi Yapay Zekâ Asistanı
Menüdeki **🤖 Asistan** sayfası (giriş gerekir). Kullanıcı "Pazartesi genel muayene için boş saat var mı?" gibi bir soru yazar:
1. Sunucu, kendi MCP sunucumuza kullanıcının oturumuyla **MCP istemcisi** olarak bağlanır ve kullanıcının görebildiği araçları alır.
2. Soru ve araç listesi Gemini API'ye gönderilir.
3. Gemini bir araç isterse araç MCP üzerinden çağrılır, sonuç Gemini'ye geri verilir.
4. Gemini'nin Türkçe cevabı ve kullanılan araçlar sayfada gösterilir.

Böylece asistan veritabanına doğrudan erişmez; Claude Desktop veya MCP Inspector ile aynı araçları, aynı yetki kurallarıyla kullanır.
