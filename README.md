# KulüpEtkinlik — Üniversite Öğrenci Kulübü Etkinlik Onay Sistemi

> **AYZ201 Web Servisleri ve API — Dönem Projesi (Konu #5)**  
> **Müşteri Problemi:** *"Öğrenci kulüplerinin etkinlik başvurusu yaptığı, danışman/SKS yetkilisinin revizyon isteyip onay veya ret verebildiği bir başvuru ve yazışma sistemi istiyoruz."*

---

## Sistem Tasarımı ve Analizi (5 Temel Başlık)

### 1. Entity (Varlıklar ve İlişki)

Sistemin merkezinde **1-N ilişkili** üç temel varlık yer alır:

* **`User` (Kullanıcı):**
  * `Id`, `FullName`, `Email` (unique), `PasswordHash` (BCrypt), `Role` (`ClubRepresentative`, `Advisor`, `SksOfficer`)
  * `ClubName` (kulüp temsilcileri için), `StudentNumber`, `Department`, `CreatedAt`
* **Ana Kayıt — `EventApplication` (1 Tarafı: Etkinlik Başvurusu):**
  * `Id`, `ApplicationCode` (unique, otomatik üretilen örn. `ETK-2026-0001`)
  * `Title` (etkinlik başlığı), `ClubName` (düzenleyen öğrenci kulübü)
  * `Category` (`Seminar`, `Workshop`, `Concert`, `Exhibition`, `SocialResponsibility`, `Sports`, `Trip`, `Other`)
  * `Description` (amaç, program, konuşmacı/sponsor detayları)
  * `Venue` (talep edilen salon/mekan), `StartDateTime`, `EndDateTime`
  * `ExpectedAttendees` (tahmini katılımcı), `EstimatedBudget` (TL, `decimal(12,2)`)
  * `RequiresSponsorship` (dış sponsorluk var mı?), `RequiresAudioVisual` (ses/görüntü ihtiyacı)
  * `Status` (`EventStatus`), `DecisionNote` (son karar/revizyon gerekçesi), `RevisionCount`
  * `ApplicantUserId` (FK → `User`), `LastReviewedByUserId` (FK → `User`, nullable)
  * `CreatedAt`, `UpdatedAt`
* **Alt Kayıt — `ApplicationReview` (N Tarafı: İnceleme Notları, Yazışma ve Durum Geçmişi):**
  * `Id`, `EventApplicationId` (FK → `EventApplication`, `Cascade Delete`), `AuthorUserId` (FK → `User`)
  * `EntryType` (`Message`, `RevisionRequest`, `RevisionSubmitted`, `StatusChange`, `ApprovalNote`, `RejectionNote`)
  * `Message`, `PreviousStatus`, `NewStatus`, `CreatedAt`

> **İlişki:** Her `EventApplication` kaydı altında zamanla birden fazla `ApplicationReview` (yazışma mesajları, revizyon istekleri, revizyon gönderimleri ve onay/ret/iptal kayıtları) birikir. Detay ucunda EF Core `Include` ile tek sorguda getirilir.

---

### 2. Role (Roller ve Veri Sahipliği)

Sistemde gerçek üniversite onay sürecini yansıtan **3 rol** tanımlıdır:

| Rol | Enum Değeri | Erişim ve Yetkiler |
| :--- | :--- | :--- |
| **Kulüp Temsilcisi** | `ClubRepresentative` | Açık kayıt (`/api/auth/register`) varsayılan olarak bu rolü verir. Yeni başvuru açabilir. **Sahiplik Kuralı:** Yalnızca kendi oluşturduğu (`ApplicantUserId == ClaimTypes.NameIdentifier`) başvuruları listeler ve detayını görür; başkasının kaydına erişmeye çalışırsa `403 Forbidden` alır. `RevisionRequested` durumundaki kendi başvurusunu güncelleyip yeniden gönderebilir, yazışma mesajı ekleyebilir ve açık başvurusunu iptal (`Cancelled`) edebilir. Onay/ret/revizyon isteği veremez. |
| **Akademik Danışman** | `Advisor` | Tüm kulüp başvurularını listeler, filtreler ve inceler. Yazışma notu ekleyebilir, `RevisionRequested` veya `Rejected` kararı verebilir. Bütçesi **≤ 25.000 TL** olan etkinlikleri `Approved` durumuna alabilir; **25.000 TL üzeri** bütçeli etkinliklere doğrudan nihai onay veremez. |
| **SKS Yetkilisi** | `SksOfficer` | Tüm kulüp başvurularını listeler, filtreler ve inceler. Bütçe sınırı olmaksızın tüm başvuruları onaylayabilir, revizyon isteyebilir veya reddedebilir; yazışma notu ekleyebilir. |

---

### 3. State (Durum Akışı)

Ana kayıt (`EventApplication`) **5 anlamlı durumdan** geçer:

```text
                       ┌──────────────────────┐
                       │    PendingReview     │  (Başvuru oluşturuldu)
                       │     (İncelemede)     │
                       └───────┬──────┬───────┘
                               │      │
          Revizyon İstendi     │      │ Onay / Ret / İptal
        (Advisor / SksOfficer) │      │
                               ▼      ▼
              ┌────────────────────┐  ┌──────────────────────────────────┐
              │ RevisionRequested  │  │  Approved  /  Rejected  /        │
              │ (Revizyon İstendi) │  │  Cancelled  (Nihai Durumlar)     │
              └─────────┬──────────┘  └──────────────────────────────────┘
                        │
        Düzenle & Gönder│ (RevisionCount++)
       (Kulüp Temsilcisi)
                        ▼
               PendingReview'a döner
```

**Engellenen (Mantıksız) Geçişler (`400 BadRequest`):**
* **`Approved`, `Rejected`, `Cancelled` nihai durumlardır:** Kapanmış başvurular yeniden açılamaz, güncellenemez, durumları değiştirilemez ve altlarına yeni yazışma/not eklenemez.
* **Revizyon beklerken doğrudan onay engeli:** `RevisionRequested` → `Approved` geçişi engellenir; kulüp önce düzenleme yapıp başvuruyu `PendingReview` durumuna göndermelidir.
* **Aynı duruma geçiş engeli:** Örneğin `RevisionRequested` → `RevisionRequested`.
* **Rol dışı geçiş engeli:** Kulüp temsilcisi `Approved`, `Rejected`, `RevisionRequested` veremez (`403 Forbidden`); yetkililer ise `Cancelled` veya doğrudan `PendingReview` seçemez (`400 BadRequest`).

---

### 4. Validation ve Business Rules (Doğrulama ve İş Kuralları)

#### A. Girdi Doğrulama Kuralları (`FluentValidation`)
1. **Başlık (`Title`):** Boş olamaz, 5–160 karakter.
2. **Kulüp Adı (`ClubName`):** Boş olamaz, 3–120 karakter.
3. **Açıklama (`Description`):** Boş olamaz, 20–2000 karakter.
4. **Mekan (`Venue`):** Boş olamaz, 3–150 karakter.
5. **Tarih ve Süre (`StartDateTime`, `EndDateTime`):**
   * Yeni başvuruda başlangıç tarihi en az **24 saat sonrasına** planlanmalıdır.
   * Bitiş tarihi başlangıç tarihinden sonra olmalıdır.
   * Etkinlik süresi **en az 30 dakika**, **en fazla 72 saat (3 gün)** olabilir.
6. **Katılımcı Sayısı (`ExpectedAttendees`):** `5` ile `2000` arasında olmalıdır.
7. **Tahmini Bütçe (`EstimatedBudget`):** `0` ile `500.000 TL` arasında olmalıdır.
8. **Kategori (`Category`):** Geçerli `EventCategory` enum değeri olmalıdır.
9. **Karar Gerekçesi (`DecisionNote`):** `RevisionRequested` veya `Rejected` kararlarında zorunlu ve en az 10 karakter; `Cancelled` kararında zorunludur.
10. **Kayıt Kuralları:** Geçerli e-posta, şifre en az 6 karakter (en az 1 harf + 1 rakam), öğrenci numarası girilirse 6–15 rakam olmalıdır.
11. **Yazışma Mesajı (`Message`):** 3–1500 karakter arasında olmalıdır.

#### B. Özgün İş Kuralları (Servis Katmanı — İhlalde `400 BadRequest`)
1. **Mekan ve Zaman Çakışması Engeli:** Aynı mekanda (`Venue`, büyük/küçük harf duyarsız) tarih aralığı kesişen `Approved` veya `PendingReview` durumunda başka bir etkinlik varsa yeni başvuru, revizyon güncellemesi ve onay işlemi `400 BadRequest` ile durdurulur.
2. **25.000 TL Bütçe Eşiği (Yetkili Onay Kuralı):** `EstimatedBudget > 25.000 TL` olan etkinliklere `Advisor` rolü nihai `Approved` veremez; yalnızca `SksOfficer` onaylayabilir (`400 BadRequest`).
3. **Dış Sponsorluk + Yüksek Katılımcı Şartı:** `RequiresSponsorship == true` ve `ExpectedAttendees > 150` ise açıklama alanı en az **60 karakter** olmalıdır (`400 BadRequest`).
4. **Nihai Kayıt Koruması:** `Approved`, `Rejected` veya `Cancelled` durumundaki kayıtlara güncelleme, durum değişimi veya yeni yazışma/not eklenemez (`400 BadRequest`).
5. **State Machine İhlali Engeli:** Tanımlı geçiş akışı dışındaki tüm durum değişiklikleri engellenir (`400 BadRequest`).

---

### 5. Event (Canlı Olaylar — SignalR)

* **Hub:** `EventApprovalHub` (`/hubs/events`) — `[Authorize]` ile JWT doğrulaması yapılır (`access_token` query parametresi).
* **Odalar (Groups):**
  * `application-{applicationId}`: Kayıt detay ekranını açan yetkili kullanıcılar (başvuru sahibi kulüp temsilcisi, danışman veya SKS) sunucuda sahiplik kontrolü geçtikten sonra bu odaya katılır (`JoinApplicationRoom`).
  * `dashboard`: Liste ekranındaki danışman/SKS kullanıcıları yeni başvuruları ve durum güncellemelerini anlık alır.
  * `user-{userId}`: Kulüp temsilcileri yalnızca kendi başvurularıyla ilgili dashboard güncellemelerini alır.
* **Yayınlanan Canlı Olaylar:**
  * `ReviewAdded`: Yeni mesaj, revizyon talebi, revizyon gönderimi veya onay/ret notu eklendiğinde ilgili `application-{id}` odasına yayınlanır.
  * `StatusChanged`: Durum değiştiğinde `application-{id}`, `dashboard` ve `user-{applicantId}` odalarına yayınlanır.
  * `ApplicationUpdated`: Kulüp revizyonu kaydedip tekrar gönderdiğinde canlı yayınlanır.
  * `ApplicationCreated`: Yeni başvuru açıldığında `dashboard` ve `user-{applicantId}` odalarına yayınlanır.

---

## Teknoloji Yığını ve Mimari

### Backend (`ClubEventApproval.Api`)
* **.NET 10 (`net10.0`) Web API** & **Scalar** (`/scalar`)
* **Katmanlı Mimari:** `Controller → Service → Generic Repository → Data (DbContext)` (Entity'ler dışarı açılmaz; tüm giriş/çıkışlar DTO'dur)
* **Middleware:** `GlobalExceptionMiddleware` (merkezi tek tip JSON hata yanıtı) + `RequestTimingMiddleware` (`X-Response-Time-Ms` başlığı ve süre logu)
* **Veritabanı:** PostgreSQL 16 + EF Core (`Npgsql`), `InitialCreate` migration ve `EfGenericRepository<T>`
* **Doğrulama & Loglama:** FluentValidation + Serilog (Konsol ve günlük dönen `logs/club-event-api-*.log`)
* **Güvenlik:** BCrypt şifre hashleme, JWT Authentication, `[Authorize]` rol kontrolleri ve `ClaimTypes.NameIdentifier` sahiplik denetimi
* **1-N & Sayfalama:** `EventApplication` ↔ `ApplicationReview` (`Include`), `PagedResult<T>` (`pageNumber`, `pageSize`)
* **Gerçek Zamanlı:** SignalR Hub + oda bazlı yayın

### Frontend (`club-event-approval-web`)
* **React + Vite** (Vanilla CSS, responsive akademik portal tasarımı)
* **Axios** ortak istemci + otomatik JWT request interceptor + `401` response interceptor
* **SignalR** (`@microsoft/signalr`) canlı liste ve canlı detay/yazışma odası
* **Ekranlar:** Giriş / Kulüp Kaydı (tek tık demo hesaplar dahil), Sayfalı Liste (filtre + arama + durum özet kartları), Yeni Başvuru / Revizyon Düzenleme Formu, Canlı Detay ve Yazışma Akışı

---

## Docker Compose ile Çalıştırma

Kök dizinde tek komutla **PostgreSQL + .NET 10 API + React (Nginx)** servislerinin tamamı ayağa kalkar:

```bash
docker compose up --build
```

Uygulama otomatik olarak veritabanı migration'larını (`InitialCreate`) uygular ve başlangıç (seed) verilerini yükler.

| Servis | Adres |
| :--- | :--- |
| **React Web Arayüzü (Nginx)** | http://localhost:3000 |
| **.NET 10 Web API** | http://localhost:5000 |
| **Scalar API Dokümantasyonu** | http://localhost:3000/scalar (veya http://localhost:5000/scalar) |
| **Sağlık Kontrolü** | http://localhost:5000/health |
| **PostgreSQL** | `localhost:5432` (`club_event_approval` / `postgres` / `postgres`) |

Durdurmak için:
```bash
docker compose down
```
Veritabanı verilerini sıfırlamak için:
```bash
docker compose down -v
```

---

## Hazır Demo Hesapları (Seed Data)

| Rol | Ad Soyad | E-posta | Şifre | Not |
| :--- | :--- | :--- | :--- | :--- |
| **Kulüp Temsilcisi** | Ayşe Yılmaz | `ayse.yilmaz@uni.edu.tr` | `Kulup123` | Bilgisayar ve Yazılım Kulübü (4 başvuru) |
| **Kulüp Temsilcisi** | Kerem Demir | `kerem.demir@uni.edu.tr` | `Kulup123` | Müzik ve Sahne Sanatları Topluluğu (2 başvuru) |
| **Akademik Danışman** | Doç. Dr. Mehmet Kaya | `danisman@uni.edu.tr` | `Danisman123` | Tüm başvuruları görür; ≤ 25.000 TL onaylayabilir |
| **SKS Yetkilisi** | Zeynep Arslan | `sks@uni.edu.tr` | `Sks12345` | Tüm başvuruları ve yüksek bütçeleri onaylayabilir |

---

## Temel API Uçları

| Metot | Yol | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/register` | Açık | Kulüp temsilcisi kaydı + JWT |
| `POST` | `/api/auth/login` | Açık | Giriş + JWT |
| `GET` | `/api/auth/me` | JWT | Aktif kullanıcı profili |
| `GET` | `/api/applications?pageNumber=1&pageSize=5` | JWT | Sayfalı, filtreli, rol kapsamlı liste |
| `GET` | `/api/applications/stats` | JWT | Durum bazlı özet sayılar |
| `GET` | `/api/applications/{id}` | JWT + Sahiplik/Yetki | Başvuru detayı ve 1-N `reviews` |
| `POST` | `/api/applications` | `ClubRepresentative` | Yeni etkinlik başvurusu |
| `PUT` | `/api/applications/{id}` | `ClubRepresentative` (Sahip) | Revizyon düzenleme ve yeniden gönderme |
| `PATCH` | `/api/applications/{id}/status` | Role göre | Onay / Ret / Revizyon Talebi / İptal |
| `POST` | `/api/applications/{id}/reviews` | JWT + Sahiplik/Yetki | Canlı yazışma mesajı / inceleme notu |
| `WS` | `/hubs/events` | JWT | SignalR gerçek zamanlı hub |

---

## Proje Dizin Yapısı

```text
ClubEventApproval/
├── ClubEventApproval.Api/
│   ├── Controllers/
│   ├── Data/
│   │   ├── Migrations/
│   │   ├── AppDbContext.cs
│   │   └── DbInitializer.cs
│   ├── DTOs/
│   ├── Entities/
│   ├── Exceptions/
│   ├── Helpers/
│   ├── Hubs/
│   ├── Middleware/
│   ├── Repositories/
│   ├── Services/
│   ├── Validators/
│   ├── Dockerfile
│   ├── Program.cs
│   └── appsettings.json
├── club-event-approval-web/
│   ├── src/
│   │   ├── api/
│   │   ├── components/
│   │   ├── constants/
│   │   ├── context/
│   │   ├── App.jsx
│   │   ├── index.css
│   │   └── main.jsx
│   ├── Dockerfile
│   ├── nginx.conf
│   └── vite.config.js
├── docker-compose.yml
├── .gitignore
└── README.md
```
