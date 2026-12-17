# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci bilgileri | |
|---|---|
| Üniversite | Sakarya Üniversitesi |
| Ders | Web Programlama |
| Dönem | 2026–2027 Güz Dönemi |
| Öğrenci numarası | b241200038 |
| Ad soyad | Ali Alper YILDIZ |
| Ders grubu | 1. Öğretim A Grubu |
| Proje türü | Bireysel |
| GitHub | https://github.com/BelugaWarriorr/VeterinerKlinigi |

## 1. Projenin amacı ve kapsamı

Pati Veteriner Kliniği, tek klinik üzerinden hizmet, veteriner hekim, evcil hayvan, aşı ve randevu yönetimi sağlayan bir ASP.NET Core MVC uygulamasıdır. Hayvan sahipleri uygun hekimi ve saati seçerek randevu oluşturabilir, kendi hayvanlarının aşı ve muayene geçmişini takip edebilir. Yönetici ve ilgili hekim randevuları yetkileri dahilinde yönetir. REST API ve Model Context Protocol (MCP) entegrasyonu, aynı iş kurallarını kullanan ek erişim yolları sunar.

- Klinik bilgileri, haftalık çalışma saatleri, hizmet süresi ve ücret yönetimi.
- Veteriner hesapları, uzmanlıklar, hizmet atamaları ve haftalık müsaitlik.
- Üye kaydı, birden fazla hayvan, tür/ırk/doğum tarihi ve kilogram cinsinden 1 gram hassasiyetinde ağırlık kaydı.
- Aşı geçmişi ve sonraki doz tarihi; tamamlanan randevularda muayene notları.
- Randevu oluşturma, düzenleme, onay, ret, iptal ve tamamlanma; geçmiş kayıtları koruyan silme kuralları.
- Dinamik klinik ana sayfası, Türkçe arayüz ve rol bazlı navigasyon.

## 2. Kullanılan teknolojiler

| Teknoloji | Kullanım |
|---|---|
| ASP.NET Core MVC / .NET 10 LTS, C# | Web uygulaması ve iş mantığı |
| EF Core 10.0.16, SQLite | Code First, migrations ve ilişkisel veri saklama |
| LINQ | Sorgulama, sahiplik denetimi, filtreleme ve DTO projeksiyonu |
| ASP.NET Core Identity | Kullanıcı hesapları, parola hashleme ve rol yetkilendirmesi |
| ModelContextProtocol.AspNetCore 2.4.1 | MCP HTTP sunucusu |
| Bootstrap 5.3.3, HTML5, CSS3, JavaScript, jQuery 3.7.1 | Duyarlı arayüz ve istemci doğrulaması |
| Git / GitHub | Sürüm kontrolü |

## 3. Kullanıcı rolleri

| Rol | Yetkiler |
|---|---|
| Admin | Klinik, hizmet ve veteriner yönetimi; randevuların yönetimi, onay/ret ve uygun durumlarda iptal/silme |
| Veteriner | Kendi profilini, hizmetlerini, müsaitliğini ve randevularını görüntüleme; kendi randevularını onaylama/reddetme, muayene tamamlandığında not girme |
| Üye (`Uye`) | Kendi hayvan ve aşı kayıtlarını yönetme; randevu oluşturma, bekleyen randevularını düzenleme/silme, kurallara uygun iptal ve muayene geçmişini görme |
| Misafir | Açık klinik ana sayfası, kayıt ve giriş ekranları |

### CRUD kapsamı

| Varlık | Oluşturma | Listeleme / detay | Düzenleme | Silme |
|---|---|---|---|---|
| Hizmet | Admin | Admin | Admin | Admin, ilişkili kayıt yoksa |
| Veteriner | Admin | Admin | Admin | Admin, ilişkili kayıt yoksa |
| Hayvan | Üye | Üye (kendi) | Üye (kendi) | Üye, ilişkili kayıt yoksa |
| Aşı | Üye | Üye (kendi) | Üye (kendi) | Üye (kendi) |
| Randevu | Üye | Yetkili rol | Üye, bekleyen kayıt | Üye, bekleyen kayıt; Admin, reddedilmiş/iptal edilmiş kayıt |

Tek klinik kapsamı nedeniyle klinik kaydı ekleme/silme yerine mevcut klinik bilgileri ve çalışma saatleri yönetilir.

## 4. Mimari

```mermaid
flowchart TD
    MVC[ASP.NET Core MVC]
    API[REST API /api]
    MCP[MCP /mcp]
    AUTH[Identity ve rol / sahiplik denetimi]
    S[PetService · VaccinationService · AppointmentService]
    DB[ApplicationDbContext / EF Core]
    SQL[(SQLite)]
    MVC --> AUTH
    API --> AUTH
    MCP --> AUTH
    AUTH --> S
    S --> DB
    DB --> SQL
```

Diyagram hayvan, aşı ve randevu iş akışlarını özetler. Klinik ve hekim yönetiminde ayrıca ilgili yönetim denetleyicileri ve veteriner servisleri bulunur. MVC, REST ve MCP yollarında kullanıcı kimliği doğrulanmış `ClaimsPrincipal` üzerinden servis katmanına aktarılır. Kullanıcıdan alınan bir sahip kimliğine güvenilmez. REST uçlarında DTO kullanılır; LINQ filtreleri veri tabanında sorgulanacak `IQueryable` üzerinde projeksiyondan önce uygulanır.

## 5. Veritabanı modeli (ER diyagramı)

Aşağıdaki diyagram dokuz klinik varlığını (mantıksal model adları) ve bunlarla ilişkili Identity kullanıcı tablosunu gösterir. EF Core fiziksel tablo adları çoğuldur. Identity'nin rol, claim, token ve diğer altyapı tabloları okunabilirlik için ayrıca çizilmemiştir; bunlar Identity migration'ı ile oluşturulur.

```mermaid
erDiagram
    AspNetUsers ||--o{ Pet : sahip
    AspNetUsers ||--o| Veterinarian : profil
    Clinic ||--o{ ClinicWorkingHour : saatler
    Clinic ||--o{ Service : hizmetler
    Clinic ||--o{ Veterinarian : hekimler
    Veterinarian ||--o{ VeterinarianService : atamalar
    Service ||--o{ VeterinarianService : atamalar
    Veterinarian ||--o{ VeterinarianAvailability : musaitlik
    Pet ||--o{ Vaccination : asilar
    Pet ||--o{ Appointment : randevular
    Service ||--o{ Appointment : hizmet
    Veterinarian ||--o{ Appointment : hekim

    AspNetUsers {
        string Id PK
        string Email
        bool EmailConfirmed
    }
    Clinic {
        int Id PK
        string Name
        string Address
        string Phone
        string Email
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        enum DayOfWeek
        time StartTime
        time EndTime
        bool IsClosed
    }
    Service {
        int Id PK
        int ClinicId FK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        bool IsActive
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK,UK
        string FullName
        string Specializations
        bool IsActive
    }
    VeterinarianService {
        int VeterinarianId PK,FK
        int ServiceId PK,FK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        enum DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        date VaccinationDate
        date NextDoseDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        datetime StartDateTime
        datetime EndDateTime
        int DurationMinutes
        decimal Price
        enum Status
        string ExaminationNote
        datetime CreatedAt
    }
```

`VeterinarianService` çoktan çoğa ilişkiyi birleşik birincil anahtarla kurar. Her veteriner profili bir Identity hesabına bağlıdır. Bir üye birden fazla hayvan kaydedebilir. Her randevu bir hayvan, hizmet ve hekime bağlıdır; fiyat ve süre randevu oluşturulduğunda ayrıca saklanır. `NextDoseDate` ve `ExaminationNote` isteğe bağlı alanlardır. İlişkili geçmişi korumak için gerekli yabancı anahtarlarda kısıtlayıcı silme davranışı kullanılır.

Migration'lar: `00000000000000_CreateIdentitySchema`, `20261209200858_InitialClinicSchema`.

## 6. Randevu iş kuralları

- Varsayılan tarih aralığı Türkiye tarihine göre yarından itibaren 15. takvim günü dahil olacak şekildedir; başlangıçlar 15 dakikalık aralıklardadır.
- Hizmetin tamamı hem klinik çalışma saatlerine hem veterinerin tek bir müsaitlik aralığına sığmalıdır.
- Aktif hekim ve hizmet seçilir; hizmet hekime atanmış olmalıdır. MVC formunda veterinerler seçilen hizmete göre filtrelenir. Başlangıç saati yalnızca sunulan uygun saatlerden seçilir; düzenlemede geçerli mevcut seçim korunur. Sunucu doğrulaması her durumda devam eder.
- Bekleyen ve onaylanan randevular aynı hekim veya aynı hayvan için çakışamaz. Bir randevunun bitişi diğerinin başlangıcına eşitse çakışma sayılmaz.
- Yeni randevu Bekliyor durumundadır. Admin veya ilgili veteriner onaylar/reddeder. Onaylanmamış bekleyen randevu, randevu günü Türkiye saatiyle 00:00 itibarıyla iptal kabul edilir; 60 saniyelik arka plan kontrolü ve okuma sırasında mantıksal süre kontrolü birlikte çalışır.
- Fiyat, süre ve diğer korunan alanlar sunucuda belirlenir. Çakışma kontrolü yazma sırasında tekrar uygulanır.
- Üye yalnızca bekleyen randevuyu düzenleyebilir veya silebilir; onaylı randevuyu başlangıcından önce iptal edebilir. Admin reddedilmiş/iptal edilmiş kayıtları silebilir. İlgili hekim onaylı randevuyu bitiş saatinden sonra tamamlayabilir; muayene notu isteğe bağlıdır ve sonradan düzenlenebilir (en fazla 4000 karakter). Tamamlanmış muayene geçmişi korunur.

| Durum | Sayısal değer |
|---|---:|
| Bekliyor | 0 |
| Onaylandı | 1 |
| Reddedildi | 2 |
| Tamamlandı | 3 |
| İptal Edildi | 4 |

## 7. REST API

API uçları salt okunurdur ve oturum açmış Üye rolü için çalışır. Üye oturumu, ASP.NET Core Identity uygulama çereziyle doğrulanır. Randevu formu uygun saatleri REST API üzerinden getirir.

| Yöntem | Uç | Açıklama |
|---|---|---|
| GET | `/api/pets` | Kendi hayvanları |
| GET | `/api/pets/{id}` | Kendi hayvanının detayı |
| GET | `/api/pets/{id}/vaccinations` | Aşı kayıtları ve sonraki doz tarihi |
| GET | `/api/appointments` | Kendi randevuları; isteğe bağlı filtreler |
| GET | `/api/appointments/{id}` | Kendi randevusunun detayı |
| GET | `/api/appointments/availability` | Hayvan, hizmet ve tarihe göre uygun saatler |

`/api/appointments` filtreleri: `petId`, `serviceId`, `veterinarianId`, `status`, `from`, `to`. Tarih filtreleri `yyyy-MM-dd` biçiminde ve dahil sınırlardır. Uygunluk için `petId`, `serviceId`, `date` zorunlu; `veterinarianId` ve düzenleme için `appointmentId` isteğe bağlıdır.

### Örnek istek ve cevap

Üye olarak giriş yaptıktan sonra tarayıcıda `https://localhost:7019/api/pets` adresi açılabilir.

```http
GET /api/pets HTTP/1.1
Host: localhost:7019
```

Oturum çerezi tarayıcı tarafından gönderilir; değeri örnekte gösterilmemiştir. Aşağıdaki HTTP 200 yanıtı 17.12.2026 tarihinde yerel test üyesinin gerçek `/api/pets` çağrısından alınmıştır. Kayıtlar eğitim amaçlı demo verilerdir; diğer oturumlarda sonuç farklı olabilir.

```json
[
  {
    "id": 2,
    "name": "Fıstık",
    "species": "Kedi",
    "breed": "Norwegian Forest Cat",
    "birthDate": "2020-01-01",
    "weight": 5.7,
    "hasHistory": true
  },
  {
    "id": 1,
    "name": "Mavi",
    "species": "Kuş",
    "breed": "Muhabbet Kuşu",
    "birthDate": "2020-01-03",
    "weight": 0.041,
    "hasHistory": true
  }
]
```

Gerçek filtre çağrısı `GET /api/appointments?petId=2` ile Fıstık'ın 22.12.2026 10:00–10:30 tarihli onaylı randevusu görüntülenmiştir (hizmet ve veteriner ID: 1). Örnek birleşik LINQ filtre isteği: `GET /api/appointments?petId=2&status=1&from=2026-12-17&to=2026-12-31`.

| HTTP kodu | Kullanım |
|---|---|
| 200 | Başarılı sorgu |
| 400 | Geçersiz parametre veya tarih aralığı |
| 401 | Oturum açılmamış |
| 403 | Rol yetkisi yetersiz |
| 404 | Kayıt yok veya üyeye ait değil |
| 409 | Uygunluk sorgusunda düzenlenemeyen randevu durumu |

## 8. MCP entegrasyonu

MCP sunucusu `ModelContextProtocol.AspNetCore` ile HTTP transport üzerinden `/mcp` adresine bağlanır. MVC ve REST ile aynı `PetService`, `VaccinationService` ve `AppointmentService` sınıflarını kullanır.

| Araç | Parametreler | İşlem |
|---|---|---|
| `hayvanlarim` | Yok | Üyenin kendi hayvanlarını listeler |
| `asi_takvimi` | `petId` | Aşı geçmişi ve sonraki doz bilgisi |
| `uygun_saatler` | `petId`, `serviceId`, `date`, isteğe bağlı `veterinarianId` | Uygun hekim ve saatler |
| `randevu_olustur` | `petId`, `serviceId`, `veterinarianId`, `date`, `startTime` | Veri yazar; uygun ise Bekliyor durumunda randevu oluşturur |

Örnek araç argümanları (kimlikler ve tarihler yerel kayıtlara göre seçilir):

```json
{"petId": 2}
```

Bu girdi `asi_takvimi` aracına aittir. `uygun_saatler` için örnek:

```json
{"petId": 2, "serviceId": 1, "date": "2026-12-22", "veterinarianId": 1}
```

`randevu_olustur` için örnek (gerçek çağrı kayıt oluşturur; önce uygunluk sorgulanmalıdır):

```json
{"petId": 2, "serviceId": 1, "veterinarianId": 1, "date": "2026-12-22", "startTime": "11:00"}
```

17.12.2026 tarihinde Inspector 2.19.0 ile gerçek `hayvanlarim` çağrısı parametresiz çalıştırılmış ve yukarıdaki REST yanıtıyla aynı iki hayvan dönmüştür. Yukarıdaki `randevu_olustur` çağrısı da başarıyla kayıt oluşturmuştur:

```json
{"success": true, "code": null, "error": null, "id": 5, "status": "Pending"}
```

Kayıt, MVC Randevularım ekranında 22.12.2026 11:00–11:30, 30 dakika, 500 TL ve Bekliyor olarak doğrulanmıştır. Ekran görüntüleri bölümünde okuma, yazma ve MVC doğrulaması yer alır.

MCP yalnızca yerel Development ortamında, loopback bağlantısı ve izin verilen Host ile çalışır. Origin başlığı taşıyan istekler reddedilir. Üye rolü ve oturum çerezi gereklidir; kullanıcı kimliği SDK tarafından sağlanır. Uzak OAuth veya üretim ortamında MCP erişimi uygulanmamıştır.

MCP Inspector ile Streamable HTTP transport kullanılarak yerel `/mcp` adresinde test edilmiştir (protokol 2025-11-25). Inspector'a yalnızca kendi yerel test üye oturumunun gerekli kimlik doğrulama başlığı girilir. Çerezler, proxy token'ları ve parolalar ekran görüntülerine veya GitHub'a konulmamalıdır. İşlem sonunda geçici kimlik bilgileri ve Inspector oturumu temizlenmelidir.

## 9. Güvenlik ve doğrulama

- Identity ile kimlik doğrulama, e-posta onayı ve rol denetimi; aktif veteriner politikası.
- Üye verilerinde sahiplik filtresi, yabancı ID ile erişime karşı koruma; veterinerin yalnızca kendi randevularında işlem yapabilmesi.
- MVC yazma işlemlerinde antiforgery koruması; istemci ve sunucu doğrulaması.
- Tür bazlı doğum tarihi ve ağırlık sınırları; en fazla üç ondalık basamak. Bu geniş uygulama sınırları klinik teşhis amacı taşımaz.
- Hesap silme sırasında parola denetimi, ilişkili kayıtların korunması ve Admin/veteriner kendi hesabını silme engeli. Parola değişiminden sonra eski oturumların erişimi engellenir.
- Gizli değerler yerel yapılandırmada tutulur. SQLite veritabanı, kimlik bilgileri ve yerel test kayıtları depoya eklenmez.
- Geliştirme ortamında e-posta onay bağlantısı kullanılabilir; gerçek e-posta gönderim altyapısı ve uzaktan MCP yetkilendirmesi kapsam dışıdır.

## 10. Kurulum ve çalıştırma (Windows / PowerShell)

Gereksinimler: Git, .NET 10 SDK, NuGet paketlerini indirebilmek için internet bağlantısı. `global.json` en az 10.0.100 SDK'yı ve aynı ana sürümde yeni özellik bandına ilerlemeyi tanımlar. Test ortamında SDK 10.0.405 kullanılmıştır.

```powershell
git clone https://github.com/BelugaWarriorr/VeterinerKlinigi.git
Set-Location VeterinerKlinigi
dotnet --version
dotnet tool restore
dotnet restore
Set-Location .\VeterinerKlinigi.Web
dotnet dev-certs https --trust
dotnet ef database update
```

Admin hesabı ilk Development başlangıcında yerel `SeedAdmin:Password` ayarı ile oluşturulur. Ödev yönergesindeki yönetici parolası yerel olarak girilmelidir. Örneğin proje klasöründe Visual Studio **Manage User Secrets** aracını kullanarak `SeedAdmin:Password` anahtarına yönergede belirtilen değeri verin. Alternatif olarak aşağıdaki PowerShell komutlarıyla geçerli oturuma özel ortam değişkeni tanımlayın; parolayı kaynak koda yazmayın.

```powershell
$secure = Read-Host 'Odevde belirtilen admin parolasi' -AsSecureString
$env:SeedAdmin__Password = [System.Net.NetworkCredential]::new('', $secure).Password
try {
    dotnet run --launch-profile https
} finally {
    Remove-Item Env:SeedAdmin__Password -ErrorAction SilentlyContinue
    $secure.Dispose()
}
```

User Secrets ile ayar yapıldıysa yalnızca `dotnet run --launch-profile https` yeterlidir. Uygulama: `https://localhost:7019`. Admin e-postası `b241200038@sakarya.edu.tr` adresidir. Başlangıçta roller, tek klinik, haftalık klinik saatleri ve altı hizmet oluşturulur. Veterinerler, onların atamaları ve müsaitlikleri, üyeler ve hayvanlar yönetim/kayıt ekranlarından oluşturulur. Depo, sunumda kullanılan yerel veritabanını içermez; temiz kurulumda sunum kayıtları kendiliğinden gelmez.

Üye kaydı için Development ortamındaki e-posta onay bağlantısı kullanılabilir. İlk kullanımda yönetici panelinden en az bir aktif veteriner oluşturup hizmet ve müsaitlik atayın; ardından üye hesabından bir hayvan ve uygun randevu oluşturun.

## 11. Test ve doğrulama

17.12.2026 tarihindeki son saat seçimi düzeltmesi üzerinde gerçekleştirilen HTTP entegrasyon ve regresyon testi: **216 PASS, 0 FAIL, 0 BLOCKED**. Son çalıştırma 22:48:26–22:51:23 arasında tamamlanmıştır. Derleme 0 hata ve 0 uyarı ile tamamlanmıştır. Testler gerçek uygulama, geçici SQLite veritabanı, yerel HTTP, Identity ve antiforgery kullanır; mevcut `app.db` hedeflenmemiştir. Kapsam: CRUD, yetki ve sahiplik, veri kalıcılığı, randevu çakışmaları ve durumları, REST filtreleri ve DTO, MCP araçları, hesap güvenliği, gram hassasiyeti ve örnek çalışma programı.

Seçili Chrome iş akışlarında masaüstü/mobil görünüm, kayıt ve form doğrulaması, randevu seçimi, onay durumu ve 0,041 kg değerinin kaydedilmesi kontrol edilmiştir. Son düzeltmede ayrıca yedi manuel tarayıcı kontrolü başarılıdır: görünür saat alanının kaldırılması, saat seçmeden kayıt engeli, seçimin vurgulanması, önceki seçimin temizlenmesi, diğer alanlar değişince sıfırlama, düzenlemede mevcut saatin korunması ve başarılı kayıt. MCP Inspector ile yerel okuma ve yazma çağrıları ve MVC kayıt doğrulaması ayrıca yapılmıştır.

Bu sayılar tüm olası senaryoların doğrulandığı anlamına gelmez. HTTP testi gerçek tarayıcı JavaScript'ini çalıştırmaz; tüm ekran boyutları, uzak MCP istemcileri, uzak OAuth, SQL performans kıyaslaması ve bazı özel zaman/eşzamanlılık sınırları kapsam dışıdır. Test betikleri ve yerel raporlar depo dışında tutulur. Testlerde geçici veritabanı kullanılmıştır; test sayısı kapsam ölçüsüdür, kod kapsama yüzdesi değildir.

## 12. Ekran görüntüleri

Görseller 17.12.2026 tarihinde yerel eğitim/demo ortamında alınmıştır. Muayene notu, ayrı geçici veritabanına eklenen temsili geçmiş randevunun gerçek veteriner arayüzünde tamamlanmasıyla oluşturulmuştur; özgün `app.db` dosyası değişmemiştir. Görseller farklı iş akışlarının anlık durumlarını gösterir.

### Klinik ana sayfası

![Klinik ana sayfası](docs/screenshots/main/01-ana-sayfa.png)

### Yönetici paneli

![Yönetici paneli](docs/screenshots/main/02-admin-paneli.png)

### Hayvana ait aşı kayıtları

![Hayvana ait aşı kayıtları](docs/screenshots/main/03-asi-gecmisi.png)

### Randevu oluşturma ve uygun saat seçimi

![Randevu oluşturma ve uygun saat seçimi](docs/screenshots/main/04-randevu-olusturma.png)

### Veterinerin tamamladığı muayene ve notu

![Veterinerin tamamladığı muayene ve notu](docs/screenshots/main/05-muayene-notu.png)

*Geçici demo veritabanı üzerinde temsili muayene kaydı.*

### REST API — GET /api/pets

![REST API — GET /api/pets](docs/screenshots/main/06-rest-api.png)

### MCP Inspector — hayvanlarim

![MCP Inspector — hayvanlarim](docs/screenshots/main/07-mcp-okuma.png)

*Inspector 2.19.0: dört araç ve başarılı okuma sonucu. Uygun saatler aracının isteğe bağlı nullable parametresinde Inspector şema uyarısı görülmektedir; protokol ve araç işlevi entegrasyon testlerinde doğrulanmıştır.*

### MCP Inspector — randevu_olustur

![MCP Inspector — randevu_olustur](docs/screenshots/main/08-mcp-yazma.png)

### MCP ile oluşturulan kaydın MVC listesinde görünmesi

![MCP ile oluşturulan kaydın MVC listesinde görünmesi](docs/screenshots/main/08b-mcp-mvc-dogrulama.png)

*Önceki MCP çağrısında oluşturulan 11:00 randevusu MVC listesinde Bekliyor durumundadır.*

Diğer arayüzler için [Ek ekran görüntüleri](docs/ekran-goruntuleri.md) sayfasına bakınız.
