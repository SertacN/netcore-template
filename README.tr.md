# netcore-template

[English](README.md) · **Türkçe**

Yeni projelere başlarken kullanılan, .NET 11 ile yazılmış bir Clean Architecture API'si.
`api/` çalışmaya hazır. `web/` boş, çünkü frontend her projede ayrıca seçiliyor.

Boş bir iskelet değil. Her üründe er geç yazılan parçalar hazır geliyor: hesaplar, oturumlar,
e-posta, bildirimler, dosya yükleme ve arka plan işleri. Yanında bir de örnek modül var:
**Reminders** (hatırlatıcılar). Template'in bütün kuralları bu modülde bir arada görülüyor. İlk
modülünü yazarken onu kopyalayabilir ya da silebilirsin.

## İçindekiler

- [Özellikler](#özellikler)
- [Yol haritası](#yol-haritası)
- [Hızlı başlangıç](#hızlı-başlangıç)
- [Komutlar](#komutlar)
    - [Migration'lar](#migrationlar)
- [Klasör yapısı](#klasör-yapısı)
- [Hatalar](#hatalar)
- [Auth](#auth)
    - [Tarayıcılar](#tarayıcılar)
    - [Mobil uygulamalar](#mobil-uygulamalar)
    - [Akışlar nasıl çalışıyor?](#akışlar-nasıl-çalışıyor)
- [Bildirimler](#bildirimler)
- [Reminders (örnek modül)](#reminders-örnek-modül)
- [E-posta](#e-posta)
- [Dosya yükleme](#dosya-yükleme)
- [Arka plan işleri](#arka-plan-işleri)
- [Rate limit'ler](#rate-limitler)
- [Production](#production)
- [İzleme](#izleme)
- [Yeni modül eklemek](#yeni-modül-eklemek)
- [Kendine uyarla](#kendine-uyarla)
- [Lisans](#lisans)

## Özellikler

🚧 = yapım aşamasında, bkz. [Yol haritası](#yol-haritası).

**Hesaplar ve oturumlar**

- E-posta ve şifreyle kayıt; e-posta onayı zorunlu. Kayıtta sadece adres ve şifre isteniyor.
  Ad, soyad ve telefon sonradan eklenebiliyor.
- Google ve Apple ile giriş. ID token'lar sağlayıcıların anahtarlarıyla doğrulanıyor.
- Misafir hesaplar: uygulama kayıt olmadan kullanılmaya başlanabiliyor. Kullanıcı sonradan
  giriş yapınca misafirin verisi hesabına taşınıyor.
- JWT access token'lar ve **rotation + tekrar kullanım tespiti** olan refresh token'lar. Daha
  önce kullanılmış bir refresh token tekrar gelirse bütün oturum kapatılıyor.
- İki ayrı taşıma yolu:
    - Tarayıcılar token'ları httpOnly cookie olarak alıyor ve token'ı hiç görmüyor.
    - Mobil uygulamalar token'ları response body'sinde alıyor.
- Hesap işlemleri:
    - şifre sıfırlama
    - profil ve şifre değiştirme
    - hesabı askıya alma (bir sonraki girişe kadar ya da belirli bir tarihe kadar)
    - hesabı silme (30 gün içinde vazgeçilebiliyor, sonra kalıcı olarak siliniyor)

**Ürün özellikleri**

- Üç kanaldan bildirim:
    - anlık (SignalR)
    - push (FCM, Expo ya da senin eklediğin bir sağlayıcı)
    - e-posta

  Her gönderim denemesi kaydediliyor.
- Veritabanında, dile göre tutulan e-posta şablonları. Admin API'si üzerinden düzenleniyor;
  değişken kontrolü ve önizleme var. Sistem mailleri (onay, sıfırlama...) düzenlenmemişse
  koddaki yerleşik metinler kullanılıyor.
- WebP'ye çevrilen resim yüklemeleri (en fazla 5 MB ve 2048 piksel).
- Çöp kutulu soft delete. Silinen kayıtlar 30 gün bekliyor, sonra kalıcı olarak siliniyor. Bu,
  `ISoftDeletable` uygulayan her entity için ek kod yazmadan çalışıyor.
- Örnek modül, **Reminders**: sayfalama ve filtreleme, etiketler (çoka-çok), soft delete ve
  çöp kutusu, zamanı gelen hatırlatıcıların bildirim olarak gönderilmesi.

**Altyapı**

- Katmanlı bir solution: Domain, Application, Infrastructure, Persistence ve API. Katmanlar
  arasındaki bağımlılık kuralı mimari testlerle korunuyor.
- Entegrasyon testleri: gerçek API'ye HTTP ile, geçici bir PostgreSQL üzerinde (Testcontainers);
  yalnızca mail sunucusu ve iş kuyruğu sahte.
- Kendi küçük mediator'ımız (`ISender`), FluentValidation, ve sabit kodlar taşıyan
  ProblemDetails hataları.
- PostgreSQL üzerinde EF Core. Tekrar denenmesi gereken işler için Hangfire, zamanı gelen işler
  için `BackgroundService` döngüleri.
- Endpoint gruplarına göre rate limiting, Serilog, OpenAPI + Scalar ve health check'ler.
- Docker Compose dosyaları: geliştirme için (PostgreSQL + Mailpit) ve Traefik arkasında
  production için. Bir de GitHub Actions deploy workflow'u var.
- HybridCache arkasında Redis (e-posta şablonları önbellekte) ve OpenTelemetry: trace'ler,
  metrikler ve loglar. Sunucuda ortak bir izleme seti (Grafana, Prometheus, Loki, Tempo)
  varsa deploy ona kendiliğinden bağlanıyor; yoksa API eskisi gibi çalışıyor.

## Yol haritası

- [x] Hesaplar ve oturumlar: e-posta + şifre, Google / Apple, misafirler, askıya alma, silme
- [x] Bildirimler: anlık, push, e-posta
- [x] Reminders örnek modülü (e-posta bildirimlerini açan Settings ile birlikte)
- [x] E-posta şablonları admin API'si
- [x] Resim yükleme
- [x] CLI komutları (`create-user`, `migrate`) ve mimari testler
- [x] Production için Docker ve deploy workflow'u
- [x] Redis önbelleği ve izleme: OpenTelemetry ile Grafana, Prometheus, Loki ve Tempo
- [x] Gerçek PostgreSQL üzerinde entegrasyon testleri (Testcontainers)
- [ ] Bildirim kutusu: listeleme, okunmamış sayısı, okundu yapma
- [ ] Adminler için kullanıcı yönetimi: arama, engelleme, rol değiştirme
- [ ] Rename script'i

Yayınlanan sürümler ve değişiklikleri Releases sayfasında.

## Hızlı başlangıç

Gerekenler: .NET 11 SDK (11.0.101 ya da daha yenisi) ve Docker.

    docker compose -f docker-compose.dev.yml up -d     # PostgreSQL, Redis ve Mailpit
    dotnet run --project api/Presentation/App.API      # ya da IDE'de F5

Development ortamında migration'lar uygulama açılırken otomatik uygulanıyor. Sonra şu adresleri
açabilirsin:

| Adres                              | Ne var                                              |
|------------------------------------|-----------------------------------------------------|
| http://localhost:5080/scalar       | API dokümanı; her endpoint'i buradan deneyebilirsin |
| http://localhost:8025              | Mailpit: API'nin gönderdiği bütün mailler burada    |
| http://localhost:5080/api/hangfire | Hangfire paneli (sadece admin'ler)                  |

İlk admin'i oluştur (şifreyi komut soruyor, en az 8 karakter):

    dotnet run --project api/Presentation/App.API -- create-user admin@example.com "Admin" "User"

`api/Presentation/App.API/App.API.http` dosyasında mobil akış ve token hırsızlığı testi için hazır
istekler var. Rider ve JetBrains HTTP Client bunları tek tıkla çalıştırıyor.

## Komutlar

| Komut                                                                                                                                                     | Ne yapar                                                 |
|-----------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------|
| `docker compose -f docker-compose.dev.yml up -d`                                                                                                          | PostgreSQL, Redis ve Mailpit'i başlatır                  |
| `docker compose -f docker-compose.dev.yml --profile full up --build`                                                                                      | API'yi de Docker'da çalıştırır (:8080)                   |
| `docker compose -f docker-compose.dev.yml --profile observability up -d`                                                                                  | Grafana (:3001): trace, metric ve loglar                 |
| `dotnet test`                                                                                                                                             | derler ve bütün testleri çalıştırır (Docker gerekir)     |
| `dotnet ef migrations add <Ad> --project api/Infrastructure/App.Persistence --startup-project api/Infrastructure/App.Persistence --output-dir Migrations` | yeni bir migration oluşturur                             |
| `dotnet ef migrations has-pending-model-changes --project api/Infrastructure/App.Persistence --startup-project api/Infrastructure/App.Persistence`        | model yeni bir migration gerektiriyor mu, söyler         |
| `dotnet App.API.dll migrate`                                                                                                                              | migration'ları uygular (production'da, deploy sırasında) |
| `dotnet App.API.dll create-user <email> <ad> <soyad> [admin\|user]`                                                                                       | onaylı bir kullanıcı oluşturur                           |

Rider kullanıyorsan bekleyen model değişikliği kontrolü paylaşılan bir run configuration olarak
hazır: çalıştırma menüsünden **EF: pending model changes?** seçeneğini seç. Ayar `.run/`
klasöründe duruyor.

### Migration'lar

- Bir entity'yi ya da konfigürasyonu değiştirdiysen migration ekle. Yorumlar, metodlar ve
  Application'daki değişiklikler migration gerektirmez. Emin değilsen bekleyen değişiklik
  kontrolünü çalıştır.
- Adı **neyin** değiştiğini anlatsın: fiil + nesne, PascalCase. Örnekler: `AddUserPhone`,
  `MakeUserNamesOptional`, `RenameReminderSentToTriggered`. Tarih yazma (zaman damgası zaten adın
  önünde), `Update1` gibi anlamsız adlar verme. Her migration tek bir mantıklı değişiklik
  içersin.
- Oluşan dosyayı uygulamadan önce **oku**. Bir sütunun adını değiştirmek bazen "sil ve yeniden
  ekle" olarak çıkar, bu da veri kaybı demektir.
- Commit'lenmiş bir migration düzenlenmez. Geri dönmek için yeni bir migration yazılır.

## Klasör yapısı

    api/Core/App.Domain                    entity'ler, enum'lar, alan sınırları
    api/Core/App.Application               use case'ler (Features/), arayüzler, mediator, validation,
                                           bildirimler, e-posta şablonları
    api/Infrastructure/App.Infrastructure  JWT, şifre hash'leme, Google/Apple doğrulama, dosya
                                           depolama, resim işleme, Hangfire, SMTP, push sağlayıcıları
    api/Infrastructure/App.Persistence     EF Core, DbContext, konfigürasyonlar, repository'ler, migration'lar
    api/Presentation/App.API               controller'lar, auth, rate limit, SignalR, arka plan servisleri
    tests/App.ArchitectureTests            katman kuralları, test olarak
    tests/App.IntegrationTests             API'ye HTTP ile, geçici bir PostgreSQL üzerinde (Testcontainers)
    web/                                   boş: frontend buraya gelecek

Bağımlılık kuralı şöyle:

- Domain hiçbir katmanı tanımaz.
- Application sadece Domain'i tanır.
- Infrastructure ve Persistence, Application'daki arayüzleri uygular.
- API hepsini birbirine bağlar.

`Features/` içinde her use case tek bir dosya: istek, validator'ı ve handler'ı birlikte.

- **CRUD modülleri** use case'leri `Commands/` ve `Queries/` klasörlerine ayırır (Reminders,
  Settings, Emails).
- **Auth** kayıtlardan değil akışlardan oluştuğu için konuya göre klasörlenir: `Registration/`,
  `Session/`, `PasswordReset/`, `Profile/`, `Lifecycle/`, `Guests/`.

## Hatalar

Her hata RFC 9457 ProblemDetails biçiminde dönüyor ve istemcinin kontrol edebileceği sabit bir
`code` taşıyor:

    { "status": 404, "title": "Not Found", "code": "reminder_not_found", "traceId": "..." }
    { "status": 400, "code": "validation_error", "errors": { "title": ["..."] } }

Handler'lar `NotFoundException`, `BadRequestException`, `ConflictException` gibi exception'ları
bir kodla birlikte atıyor. Tek bir exception handler bunları cevaba çeviriyor. Controller'lar hiç
hata cevabı oluşturmuyor.

## Auth

### Tarayıcılar

    POST  /api/v1/auth/register              202, onay maili gönderir
    POST  /api/v1/auth/verify-email          adresi onaylar ve giriş yapar
    POST  /api/v1/auth/resend-verification   202
    POST  /api/v1/auth/login
    POST  /api/v1/auth/external              Google / Apple
    POST  /api/v1/auth/guest
    POST  /api/v1/auth/refresh               refresh cookie'sini okur
    POST  /api/v1/auth/logout
    POST  /api/v1/auth/forgot-password       her zaman 202
    POST  /api/v1/auth/reset-password
    POST  /api/v1/auth/reactivate            tarihli askıyı erken bitirir
    GET   /api/v1/auth/me
    PATCH /api/v1/auth/me                    ad, soyad, telefon, şifre
    POST  /api/v1/auth/me/suspend            { until? }
    POST  /api/v1/auth/me/delete             { password } ya da { provider, idToken }

Token'lar sadece httpOnly cookie olarak taşınıyor:

- `access_token` her isteğe gidiyor (`path=/`).
- `refresh_token` sadece `/api/v1/auth` altına gidiyor (`path=/api/v1/auth`). Bu yüzden
  tarayıcının cookie panelinde başka sayfalardayken görünmeyebilir.

Hiçbir response body'sinde token yok.

### Mobil uygulamalar

    POST  /api/v1/auth/mobile/{guest,verify-email,reactivate,login,external,refresh,logout}
    PATCH /api/v1/auth/mobile/me

Bu endpoint'ler `{ user, tokens: { accessToken, refreshToken } }` döndürüyor.

- Refresh token'ı Keychain'de (iOS) ya da Keystore'da (Android), access token'ı bellekte tut.
- Access token'ı her istekte `Authorization: Bearer ...` başlığıyla gönder.
- `PATCH /me`, şifre değişmediyse `tokens: null` döndürüyor.

Diğer auth endpoint'leri token döndürmüyor; iki istemci de onları kullanıyor.

### Akışlar nasıl çalışıyor?

- **Kayıt:** 202 dönüyor ve `{Frontend:BaseUrl}/verify-email?token=...` linkini mailliyor. O
  sayfa token'ı `verify-email`'e gönderiyor; adres onaylanıyor ve kullanıcı giriş yapmış oluyor.
    - Onaylanmamış hesaplar giriş yapamıyor ve 7 gün sonra siliniyor.
    - Onaylanmamış bir adresle tekrar kayıt olunabiliyor; önceki linkler geçersiz oluyor.
- **Giriş:** Kayıtlı olmayan bir adres ve yanlış bir şifre için aynı cevap dönüyor (`invalid_credentials`, 401), üstelik
  aynı sürede. Onaylanmamış bir adres 403
  `email_not_verified` döndürüyor, ama sadece şifre doğruysa.
- **Google / Apple:** `external`, sağlayıcının kendi SDK'sından gelen
  `{ provider: "google" | "apple", idToken }` bilgisini alıyor.
    - Bağlı bir hesap varsa giriş yapılıyor.
    - Adres yeniyse onaylı ama şifresiz yeni bir hesap açılıyor.
    - Aynı adreste onaylı bir hesap varsa iki hesap birbirine bağlanıyor.
    - Aynı adreste onaylanmamış bir hesap varsa o hesabın şifresi siliniyor. Böylece şifreyi
      belirleyen kişi hesabı ele geçiremiyor.

  Kabul edilen client id'leri `ExternalAuth:GoogleClientIds` ve `ExternalAuth:AppleClientIds`
  ayarlarına yazılıyor.
- **Şifre sıfırlama:** `/reset-password?token=...` linkini mailliyor ve her zaman 202 dönüyor.
  Sıfırlama bütün cihazlardan çıkış yaptırıyor ve diğer sıfırlama linklerini geçersiz kılıyor.
- **Askıya alma:** `until` gönderilmezse askı bir sonraki girişe kadar sürüyor. Tarihli bir askı
  o tarihe kadar girişi engelliyor. Giriş denemesi 403 `account_suspended` döndürüyor ve
  `/reactivate-account?token=...` linkini mailliyor.
- **Silme:**
    - Kullanıcı şifresiyle (ya da güncel bir Google / Apple ID token'ıyla) kimliğini onaylıyor.
    - Bütün cihazlardan çıkış yapılıyor ve silme tarihi mail ile bildiriliyor.
    - 30 gün içinde giriş yapılırsa silme iptal ediliyor.
    - Bu süreden sonra kullanıcı, ona ait bütün satırlar (veritabanındaki cascade'lerle) ve
      dosyaları siliniyor.
- **Misafirler:** `guest`, kimliği olmayan bir hesap açıyor. `login`, `verify-email` ve
  `external` sırasında misafirin verisi hesaba taşınıyor:
    - Mobil uygulamalar misafirin refresh token'ını `guestRefreshToken` olarak gönderiyor.
    - Tarayıcılar bunu zaten cookie olarak gönderiyor.

  Her modül kendi satırlarını bir `IGuestMerger` ile taşıyor. 180 gün görülmeyen misafirler
  siliniyor.
- **Refresh:** Token her kullanımda yenileniyor. Kullanılmış bir token 10 saniye içinde tekrar
  gelirse bu bir yarış durumu sayılıyor (ör. ikinci bir sekme). Daha sonra gelirse hırsızlık
  sayılıyor ve bütün oturum iptal ediliyor.

Açık kayıt istemiyorsan `register` action'ını sil ve kullanıcıları `create-user` ile oluştur.

## Bildirimler

Feature'lar SignalR'ı, push'u ya da SMTP'yi doğrudan çağırmıyor. Tek bir arayüz kullanıyorlar:

    await notifier.NotifyAsync(new(userId, "reminder.due", title, body, sourceId: reminder.Id), ct);

`INotifier` bir `Notification` satırı kaydediyor ve her kanal için bir Hangfire işi kuyruğa
koyuyor:

| Kanal   | Ne zaman                                           | Nasıl                                                    |
|---------|----------------------------------------------------|----------------------------------------------------------|
| Anlık   | her zaman                                          | türünün adını taşıyan bir SignalR olayı (`reminder.due`) |
| Push    | kullanıcının kayıtlı cihazı varsa                  | her cihaza, cihazın sağlayıcısı üzerinden                |
| E-posta | kullanıcı ayarlardan açtıysa (ve adresi onaylıysa) | bildirimin metni mail şablonuyla                         |

Her kanal bir `NotificationDelivery` satırı: önce `pending`, sonra `sent` (servis kabul etti) ya
da `failed` (son hatayla birlikte). Askıya alınmış ya da silinmeyi bekleyen hesaplara bildirim
gitmiyor.

**Push cihazları.** Uygulamalar token'larını her açılışta kaydediyor, çıkış yaparken siliyor:

    PUT    /api/v1/me/push-devices          { provider, token }
    DELETE /api/v1/me/push-devices/{id}

Sağlayıcılar: `fcm`, `expo` ve `log` (geliştirme ortamı için; mesajı loga yazıyor). Başka bir
servis eklemek (APNs, OneSignal...) `Infrastructure/Push` altına tek bir `IPushProvider` sınıfı
yazmak demek.

Bütün zinciri `POST /api/v1/me/notifications/test` ile deneyebilirsin.

**İstemciden anlık bildirim dinlemek:**

    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/api/hubs/app', { accessTokenFactory: () => token }) // tarayıcılarda cookie var, factory gerekmez
      .withAutomaticReconnect().build();
    conn.on('reminder.due', n => console.log(n));
    await conn.start();

## Reminders (örnek modül)

    GET    /api/v1/reminders                 ?status=&tag=&page=&perPage=   (perPage en fazla 100)
    GET    /api/v1/reminders/{id}
    POST   /api/v1/reminders                 201
    PATCH  /api/v1/reminders/{id}
    DELETE /api/v1/reminders/{id}            çöp kutusuna
    GET    /api/v1/reminders/trash
    POST   /api/v1/reminders/{id}/restore
    DELETE /api/v1/reminders/trash/{id}      kalıcı olarak siler

Bu modülde neler görülüyor?

- **Sahiplik:** Her sorgu o anki kullanıcıyla sınırlı. Başkasına ait bir id 404 döndürüyor,
  asla 403 değil.
- **Sayfalama ve filtreleme:** sayfa boyutu sınırlı, sıralama da her seferinde aynı sonucu
  veriyor.
- **Çoka-çok ilişki:** Etiketler isim olarak gönderiliyor. Olmayanlar oluşturuluyor; `İstanbul`
  ile `istanbul` aynı etiket sayılıyor.
- **Soft delete ve çöp kutusu:** Silinen bir hatırlatıcı `deletedAt` ve `purgeAt` alanlarını
  gösteriyor. O tarihe kadar geri alınabiliyor, 30 gün sonra resmiyle birlikte kendiliğinden
  siliniyor.
- **Zamanı gelen işler:**
    - `DueReminderDispatcher` her 30 saniyede bir uyanıyor.
    - Zamanı gelmiş hatırlatıcıları tek bir `UPDATE ... FOR UPDATE SKIP LOCKED ... RETURNING`
      sorgusuyla alıyor. Bu, API'nin birden fazla kopyası çalışırken de güvenli.
    - Hatırlatıcıları `Triggered` yapıyor ve her birini bildirimi gönderen bir Hangfire işine
      teslim ediyor.

**Settings** bire-bir ilişkinin örneği (`User` ↔ `UserSettings`):

    GET /api/v1/me/settings
    PUT /api/v1/me/settings    { timeZone, language, emailNotifications }

`null` "seçilmedi" demek; istemci bu durumda cihazın değerlerini kullanıyor. Satır ilk kayıtta
oluşuyor. E-posta bildirimleri kullanıcı açarsa geliyor.

## E-posta

- **Dil:** İstemci dili `Accept-Language` başlığıyla gönderiyor; backend bir dil listesi
  tutmuyor. Bir çeviri yoksa üst dile (`de-AT` → `de`), o da yoksa varsayılan dile düşülüyor.
- **Sistem şablonları** (onay, sıfırlama, yeniden açma, silme) admin API'sinden düzenlenip
  çevrilebiliyor. "Sil" sadece yerleşik metne geri dönüyor.
- **Kendi şablonların** (kampanya, duyuru) aynı API'den oluşturuluyor.
- **Değişkenler:** `{{name}}` ve `{{link}}` gibi değişkenler kaydederken kontrol ediliyor;
  bilinmeyen ya da zorunlu olup eksik bir değişken varsa şablon kaydedilmiyor. Kullanıcının adı
  yoksa `{{name}}` yerine adresin `@` öncesi kullanılıyor; böylece hiçbir mail "Hello ," diye
  başlamıyor.

Admin API'si (`/api/v1/admin/emails`) şunları yapıyor:

- şablonları ve kullanabilecekleri değişkenleri listelemek
- bir çeviriyi okumak, kaydetmek ve silmek
- örnek değerlerle önizlemek
- birkaç kullanıcıya ya da adrese göndermek

Geliştirme ortamında bütün mailler Mailpit'e düşüyor.

## Dosya yükleme

    POST /api/v1/uploads/image     multipart/form-data, alan adı "file"   201 { url }

Dosya önce çözülüyor (decode). Sonra yönü düzeltiliyor, 2048 piksele küçültülüyor ve WebP olarak
yeniden kodlanıyor. İstemcinin bildirdiği `Content-Type`'a ve dosya uzantısına güvenilmiyor;
resim olarak çözülemeyen bir dosya `invalid_image` döndürüyor.

Dönen URL bir alana kaydediliyor (ör. `Reminder.ImageUrl`). Her kullanıcının dosyaları tek bir
klasörde duruyor, bu yüzden bir hesap silinince dosyaları da tek seferde siliniyor. Dosyalar
`/api/v1` dışında, `/api/uploads/*` adresinden sunuluyor, çünkü bu URL'ler veritabanında
saklanıyor.

## Arka plan işleri

İki araç, iki farklı iş:

- **Hangfire:** Bir kez yapılması ve gerekirse tekrar denenmesi gereken işler için: mail, push,
  dosya silme.
    - `IBackgroundJob<TPayload>` uygula ve `SaveChangesAsync`'ten sonra
      `IJobQueue.Enqueue<TJob, TPayload>(payload)` ile kuyruğa koy.
    - Hata olursa üç kez deneniyor. İşler iki kez çalıştığında zarar vermemeli.
- **`BackgroundService` + `PeriodicTimer`:** "Her N dakikada bir bak, zamanı gelen bir şey var
  mı" işleri için.
    - `DueReminderDispatcher` (30 saniyede bir).
    - `PeriodicCleanup` (saatte bir): onaylanmamış kayıtlar, süresi dolan silme istekleri, uzun
      süre görülmeyen misafirler, süresi dolmuş linkler ve çöp kutusu.

  `AddHostedService` ile kaydediliyorlar. API'nin her kopyasında ayrı çalıştıkları için yaptıkları
  işin iki kez yapıldığında zarar vermemesi gerekiyor.

## Rate limit'ler

| Policy           | Sınır           | Kullanan endpoint'ler                               |
|------------------|-----------------|-----------------------------------------------------|
| `register`       | 15 dakikada 5   | kayıt                                               |
| `login`          | 15 dakikada 10  | giriş, Google/Apple girişi, hesap silme             |
| `refresh`        | 15 dakikada 100 | refresh                                             |
| `account-emails` | 15 dakikada 5   | onay mailini tekrar gönderme, şifremi unuttum       |
| `mail-links`     | 15 dakikada 20  | e-posta onayı, şifre sıfırlama, hesabı yeniden açma |
| `guest`          | saatte 10       | misafir oturumları                                  |
| `uploads`        | 15 dakikada 60  | resim yükleme                                       |

Sınırlar istemcinin IP adresine göre uygulanıyor. `Proxy:Hops`, API'nin önünde kaç proxy olduğunu
söylüyor; gerçek adres `X-Forwarded-For` içinden buna göre bulunuyor:

| Kurulum                              | `Proxy:Hops`     |
|--------------------------------------|------------------|
| Proxy yok                            | `0` (varsayılan) |
| Traefik                              | `1`              |
| Cloudflare (turuncu bulut) + Traefik | `2`              |

`0` iken bu başlıklar yok sayılıyor. `2` kullanıyorsan Traefik'in de
[Cloudflare adreslerine](https://www.cloudflare.com/ips) güvenmesi gerekiyor
(`--entryPoints.<ad>.forwardedHeaders.trustedIPs=...`), yoksa her istemci Cloudflare gibi görünür.
Değeri gerçek proxy sayısından büyük yapma ve API'ye yalnızca proxy üzerinden erişilebilsin. Aksi
hâlde istemciler IP adreslerini uydurabilir.

## Production

Sunucuda `traefik-net` adlı harici ağa sahip çalışan bir Traefik olduğu varsayılıyor.

    cp .env.example .env    # DOMAIN, SERVICE_NAME, DB_*, JWT_*, SMTP_*, ExternalAuth -> gerçek değerler
    sh scripts/compose.sh up -d --build
    sh scripts/compose.sh exec api dotnet App.API.dll migrate

`scripts/compose.sh`, `docker compose`'un üstüne tek bir kontrol ekliyor: sunucuda bir izleme seti
varsa ona bağlanıyor (bkz. [İzleme](#izleme)).

`.github/workflows/deploy.yml`, `main`'e yapılan her push'ta bunu kendisi yapıyor. Bunun için
`DEPLOY_PATH` değişkeninin ve `VPS_HOST`, `VPS_USER`, `VPS_SSH_KEY` secret'larının tanımlanması
gerekiyor.

- Migration'lar deploy sırasında `migrate` komutuyla uygulanıyor, uygulama açılırken asla.
- Redis yalnızca önbellek: diske yazmıyor, 128 MB ile sınırlı, dolunca en uzun süredir
  okunmayan anahtarlar siliniyor. Kaybolursa veri kaybı olmaz.
- Veritabanının yanında `uploads` volume'unu da yedekle. Yüklenen dosyalar veritabanı yedeğinde
  yok.
- Runtime'ı güncel tut: bir .NET güvenlik güncellemesi çıktığında imajları yeniden build et.

## İzleme

API trace, metric ve loglarını OpenTelemetry (OTLP) ile `OpenTelemetry:Endpoint`'teki adrese
gönderiyor. Adres boşsa hiçbir şey gönderilmiyor. Hata cevaplarındaki `traceId`, isteğin trace
id'si: Grafana'ya yapıştırınca o isteğin trace'i ve logları açılıyor.

**Geliştirme.** Grafana, Prometheus, Loki, Tempo ve bir collector tek konteynerde:

    docker compose -f docker-compose.dev.yml --profile observability up -d

Grafana: <http://localhost:3001>, pano **Apps → App overview**. API hem IDE'den hem
`--profile full` ile çalışırken `localhost:4317`'ye kendiliğinden gönderiyor.

**Production.** Sunucu başına bir izleme seti; Traefik gibi, sunucudaki bütün uygulamalar onu
paylaşıyor. Bu reponun parçası değil: sunucu başına bir kez kurulur, ilk deploy'dan önce ya da
sonra.

API setten şunları bekliyor:

|                               |                                                                                                                |
|-------------------------------|----------------------------------------------------------------------------------------------------------------|
| Docker ağı                    | `monitoring-net`, seti kurunca oluşur                                                                          |
| Collector                     | `otel-collector` adıyla, 4317 portunda OTLP gRPC                                                               |
| Depolar                       | collector'ın arkasında trace, metric (`--web.enable-otlp-receiver` ile Prometheus) ve log depoları             |
| Grafana veri kaynağı uid'leri | [`observability/app-overview.json`](observability/app-overview.json) panosu için `prometheus`, `loki`, `tempo` |

Sonra sunucudaki her uygulama için:

1. `.env`'de ona kendi adını ver: `SERVICE_NAME=shop`. Aynı adı taşıyan iki uygulama Grafana'da
   tek uygulama gibi görünür.
2. Deploy et ya da uygulamanın klasöründe `sh scripts/compose.sh up -d` çalıştır. Script
   `monitoring-net`'i görüyor, [`docker-compose.monitoring.yml`](docker-compose.monitoring.yml)'i
   ekliyor ve API ağa katılıyor.
3. Bir iki dakika içinde uygulama Grafana'daki `service` listesinde görünür.

Set yoksa deploy logunda `no monitoring-net network` yazıyor ve API eskisi gibi çalışıyor.
Dışarıya yalnızca Grafana'yı aç (Traefik üzerinden, girişli); depoların ve collector'ın port
açmasına gerek yok. Loglar ayrıca `logs/` klasörüne de yazılmaya devam ediyor, set çalışmazken
bir şey kaybolmuyor.

## Yeni modül eklemek

`Features/Reminders` klasörünü ve controller'ını kopyala, adlarını değiştir. Sonra:

1. Entity'yi (Domain), konfigürasyonunu ve repository'sini (Persistence) ekle.
2. Repository'yi `Persistence/DependencyInjection.cs` içinde kaydet.
3. `UserId` taşıyan her tablo silmede cascade ile bağlanmalı. Yoksa hesap silme bir foreign key
   hatasıyla durur. Misafir verisinin girişten sonra da kalması gerekiyorsa bir `IGuestMerger`
   yaz.
4. Migration oluştur, oku, uygula.

Handler'lar, validator'lar ve guest merger'lar otomatik olarak bulunuyor.

## Kendine uyarla

- [ ] `scripts/rename.ps1 -Name ProjenininAdi` 🚧
- [ ] Compose dosyalarındaki `name: app` ve `app_*` ile başlayan container ve router adlarını
  değiştir
- [ ] `Features/Reminders` ve `Features/Settings` klasörlerini (controller'ları, entity'leri,
  konfigürasyonları ve dispatcher ile birlikte) sil ya da ilk modülüne dönüştür
- [ ] Gerekmiyorsa kaldır: SignalR (`Realtime/`), Hangfire (`BackgroundJobs/` ve `AddHangfire`
  satırları), dosya yükleme, Google / Apple girişi ya da misafir hesaplar
- [ ] `web/` klasörüne bir frontend koy (bkz. [web/README.md](web/README.md))

## Lisans

[MIT](LICENSE)
