# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci Bilgileri | |
|---|---|
| Üniversite | Sakarya Üniversitesi |
| Ders | Web Programlama |
| Dönem | 2026-2027 Güz Dönemi |
| Öğrenci Numarası | b241200038 |
| Ad Soyad | Ali Alper YILDIZ |
| Ders Grubu | 1. Öğretim A Grubu |
| Proje Türü | Bireysel |
| GitHub | https://github.com/BelugaWarriorr/VeterinerKlinigi |

## 1. Projenin Amacı

Bu proje, Web Programlama dersi kapsamında öğrenilen teorik ve pratik bilgilerin gerçek bir probleme uygulanması amacıyla geliştirilmektedir.

Projenin temel amacı, veteriner kliniklerinde gerçekleştirilen randevu, muayene, aşı takibi ve hasta yönetimi işlemlerinin web tabanlı bir sistem üzerinden yürütülmesini sağlamaktır.

Sistem ayrıca REST API ve Model Context Protocol (MCP) entegrasyonu sayesinde verilerin farklı uygulamalar ve yapay zekâ asistanları tarafından yetki dahilinde kullanılabilmesini hedeflemektedir.

## 2. Projenin Kapsamı

### Klinik Yönetimi

- Klinik çalışma saatlerinin tanımlanması
- Klinik hizmetlerinin yönetilmesi
- Hizmet sürelerinin ve ücretlerinin belirlenmesi

### Veteriner Hekim Yönetimi

- Veteriner hekim kayıtlarının yönetilmesi
- Uzmanlık alanlarının tanımlanması
- Hekimlerin verebildiği hizmetlerin belirlenmesi
- Müsaitlik saatlerinin yönetilmesi

### Evcil Hayvan ve Hasta Takibi

- Hayvan sahiplerinin sisteme üye olması
- Birden fazla evcil hayvan kaydedilebilmesi
- Evcil hayvanların tür, ırk, doğum tarihi ve kilo bilgilerinin tutulması
- Aşı geçmişinin ve yaklaşan aşı tarihlerinin takip edilmesi
- Muayene notlarının kaydedilmesi

### Randevu Yönetimi

- Evcil hayvan, hizmet ve veteriner hekim seçimi
- Hekim müsaitliğinin kontrol edilmesi
- Hizmet süresine göre randevu çakışmalarının engellenmesi
- Randevu onay ve ret mekanizması
- Geçmiş randevuların görüntülenmesi

## 3. Kullanılacak Teknolojiler

| Teknoloji | Kullanım Amacı |
|---|---|
| ASP.NET Core MVC (.NET 10 LTS) | Web uygulaması geliştirme |
| C# | Backend programlama |
| Entity Framework Core | Veritabanı işlemleri |
| SQLite | İlişkisel veritabanı |
| Code First ve Migration | Veritabanı modelleme |
| LINQ | Veri sorgulama ve filtreleme |
| ASP.NET Core Identity | Kimlik doğrulama ve yetkilendirme |
| REST API | Veri hizmetlerinin sunulması |
| DTO | Veri transferi |
| ModelContextProtocol.AspNetCore | MCP sunucusu |
| Bootstrap 5 | Arayüz tasarımı |
| HTML5 ve CSS3 | Web sayfalarının oluşturulması |
| JavaScript ve jQuery | İstemci tarafı işlemler |
| Git ve GitHub | Sürüm kontrolü |
| Visual Studio Community 2026 | Geliştirme ortamı |

## 4. Kullanıcı Rolleri

### Admin

- Klinik ve hizmet yönetimi
- Veteriner hekim yönetimi
- Kullanıcı yönetimi
- Randevuların yönetilmesi
- Sistem genelindeki verilerin görüntülenmesi

### Veteriner

- Kendi randevularını görüntüleme
- Randevuları onaylama veya reddetme
- Muayene notu oluşturma
- Yetkisi dahilindeki hasta kayıtlarını görüntüleme

### Üye (Hayvan Sahibi)

- Sisteme kayıt olma ve giriş yapma
- Kendi evcil hayvanlarını yönetme
- Randevu oluşturma
- Kendi randevularını görüntüleme
- Evcil hayvanlarının aşı ve muayene geçmişini takip etme

## 5. Proje Mimarisi

Proje, ASP.NET Core MVC mimarisi temel alınarak geliştirilecektir.

MVC denetleyicileri, REST API ve MCP araçlarının ortak bir servis katmanı üzerinden çalışması sağlanacaktır. Böylece iş kurallarının farklı bileşenlerde tekrar yazılması önlenecektir.

Veritabanı işlemleri Entity Framework Core kullanılarak gerçekleştirilecektir.

## 6. REST API Entegrasyonu

Proje kapsamında veritabanı ile iletişim sağlayan REST API uçları geliştirilecektir.

API hizmetlerinde LINQ sorguları, DTO modelleri ve uygun HTTP durum kodları kullanılacaktır.

API uçları ve örnek istek/cevap içerikleri geliştirme sürecinde bu bölüme eklenecektir.

## 7. MCP ve Yapay Zekâ Entegrasyonu

Uygulamada, yapay zekâ asistanlarının sistemle iletişim kurabilmesini sağlayan bir MCP sunucusu geliştirilecektir.

Planlanan MCP araçları:

- `uygun_saatler`: Uygun veteriner hekimleri ve randevu saatlerini listeleme.
- `asi_takvimi`: Evcil hayvanın aşı geçmişini ve yaklaşan aşı tarihlerini görüntüleme.
- `randevu_olustur`: Uygunluk kontrolü yaparak yeni randevu oluşturma.

MCP araçları yetkilendirme mekanizması ile korunacak ve kullanıcıların yalnızca erişim yetkisine sahip oldukları veriler üzerinde işlem yapması sağlanacaktır.

## 8. Güvenlik ve Doğrulama

- ASP.NET Core Identity ile kimlik doğrulama
- Rol bazlı yetkilendirme
- Kullanıcı bazlı veri erişim kontrolü
- İstemci ve sunucu tarafında veri doğrulama
- Hassas bilgilerin GitHub deposu dışında tutulması

## 9. Veritabanı Modeli

Veritabanı modeli ve ER diyagramı, veritabanı tasarımı tamamlandığında bu bölüme eklenecektir.

## 10. Kurulum ve Çalıştırma

Uygulamanın kurulum adımları, bağımlılıkları ve veritabanı oluşturma komutları geliştirme sürecinde bu bölüme eklenecektir.

## 11. Uygulama Ekran Görüntüleri

Uygulama arayüzüne, REST API testlerine ve MCP istemcisi üzerinden gerçekleştirilen araç çağrılarına ait ekran görüntüleri ilgili geliştirmeler tamamlandığında eklenecektir.

## 12. Proje Durumu

**Geliştirme aşamasında**

Proje başlangıç tarihi: 08.12.2026

- [x] GitHub deposunun oluşturulması
- [x] Geliştirme ortamının kontrol edilmesi
- [ ] ASP.NET Core MVC projesinin oluşturulması
- [ ] Veritabanı tasarımı ve migration işlemleri
- [ ] Kimlik doğrulama ve yetkilendirme
- [ ] Klinik ve hizmet yönetimi
- [ ] Veteriner hekim yönetimi
- [ ] Evcil hayvan ve aşı yönetimi
- [ ] Randevu sistemi
- [ ] REST API entegrasyonu
- [ ] MCP entegrasyonu
- [ ] Arayüz tasarımı
- [ ] Test ve doğrulama
- [ ] Proje raporunun tamamlanması
