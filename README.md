# ✉️ Postane — Kurumsal E-posta Yönetim Sistemi

ASP.NET Core MVC ve ASP.NET Core Identity ile geliştirilmiş, kullanıcıların sistem içinde güvenle mesajlaşabildiği modern bir e-posta yönetim uygulaması.

Proje, **MYAcademy** eğitim programındaki 16 adımlık case çalışmasına göre geliştirildi. Case'lerin hepsi tamamlandı ve uçtan uca test edildi.

---

## 📋 İçindekiler
- [Öne Çıkanlar](#-öne-çıkanlar)
- [Kullanılan Teknolojiler](#-kullanılan-teknolojiler)
- [Kurulum](#-kurulum)
- [Özellikler (16 Case)](#-özellikler-16-case)
- [Mimari ve Klasör Yapısı](#-mimari-ve-klasör-yapısı)
- [Tasarım Kararları](#-tasarım-kararları)
- [Güvenlik](#-güvenlik)
- [Veritabanı Migration'ları](#-veritabanı-migrationları)

---

## ✨ Öne Çıkanlar

- 🔐 **E-posta doğrulamalı kayıt:** 6 haneli kod, 5 dakika geçerlilik, deneme sınırı
- 📥 **Gelen kutusu, gönderilenler, taslaklar, yıldızlılar, çöp kutusu**
- 👤 **Kişiye özel yıldız, etiket ve silme:** Bir kullanıcının işlemi karşı tarafı etkilemez
- 🏷️ **Renkli ve ikonlu etiketler:** İş, Kişisel, Önemli, Eğitim, Finans, Diğer
- 📊 **Dashboard:** Kişisel istatistikler ve son 7 günlük mesaj trafiği grafiği
- 🔑 **Şifre sıfırlama:** Süreli ve tek kullanımlık güvenli bağlantı
- 🎨 **Responsive arayüz:** Adaçayı yeşili, şeftali ve gök mavisi tonlarında, mobil uyumlu
- 🚧 **Özel hata sayfaları:** 401, 403, 404, 500

---

## 🛠 Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Framework | ASP.NET Core MVC (.NET 9) |
| Kimlik doğrulama | ASP.NET Core Identity |
| ORM | Entity Framework Core 9 (Code First, Migration) |
| Veritabanı | Microsoft SQL Server (Express) |
| E-posta | MailKit 5 / MimeKit (Gmail SMTP) |
| Arayüz | Bootstrap 5, Bootstrap Icons, Inter yazı tipi |
| Grafik | Chart.js 4 |
| Doğrulama | DataAnnotations + jQuery Unobtrusive Validation |

---

## 🚀 Kurulum

### Gereksinimler
- .NET 9 SDK
- SQL Server veya SQL Server Express
- Visual Studio 2022 (17.12+) ya da `dotnet` CLI
- E-posta göndermek için bir Gmail hesabı ve [uygulama şifresi](https://myaccount.google.com/apppasswords)

### 1. Projeyi indir
```bash
git clone <repo-adresi>
cd MYAcademy_IdentityEmail
```

### 2. Veritabanı bağlantısını ayarla
`MYAcademy_IdentityEmail/appsettings.json` dosyasındaki bağlantı cümlesini kendi SQL Server adresine göre düzenle:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(local)\\SQLEXPRESS;Database=IdentityEmailDbNight;Integrated Security=true;TrustServerCertificate=true;"
}
```

### 3. SMTP bilgilerini User Secrets'a ekle
> ⚠️ SMTP şifresi **asla** koda ya da `appsettings.json` dosyasına yazılmaz.

Visual Studio'da projeye sağ tıkla → **Manage User Secrets** → açılan `secrets.json` dosyasına şunu yaz:
```json
{
  "EmailSettings": {
    "SenderEmail": "senin@gmail.com",
    "UserName": "senin@gmail.com",
    "Password": "xxxx xxxx xxxx xxxx"
  }
}
```
CLI ile aynı işlem:
```bash
cd MYAcademy_IdentityEmail
dotnet user-secrets set "EmailSettings:SenderEmail" "senin@gmail.com"
dotnet user-secrets set "EmailSettings:UserName" "senin@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "xxxx xxxx xxxx xxxx"
```

### 4. Veritabanını oluştur
Package Manager Console'da:
```powershell
Update-Database
```
CLI ile:
```bash
dotnet ef database update
```

### 5. Çalıştır
```bash
dotnet run --launch-profile https
```
Tarayıcıda `https://localhost:7292` adresini aç. Uygulama ilk açılışta standart etiketleri (İş, Kişisel, Önemli, Eğitim, Finans, Diğer) kendisi ekler.

---

## 📦 Özellikler (16 Case)

| # | Case | Öne çıkan detaylar |
|---|---|---|
| 01 | **Kullanıcı kayıt** | Ad, soyad, kullanıcı adı, e-posta ve şifre alanları; Identity şifre politikası; Türkçe hata mesajları; şifre gücü göstergesi |
| 02 | **E-posta doğrulama** | MailKit ile 6 haneli kod; 5 dakika geçerlilik; 60 saniyede bir yeniden gönderim; 5 hatalı denemede kod iptali; doğrulanmamış hesap giriş yapamaz |
| 03 | **Giriş ve güvenlik** | Kullanıcı adı **veya** e-postayla giriş; Beni hatırla (14 gün); 5 hatalı girişte 5 dakika kilit; güvenli çıkış (POST + CSRF); global `[Authorize]` |
| 04 | **Gelen kutusu** | Gönderenin adı ve soyadı; içerik ön izlemesi; okundu/okunmadı; dinamik sayaçlar; gönderen, konu ve içerikte arama |
| 05 | **Gönderilenler** | Alıcı bilgisi; okundu bilgisi (✓ iletildi, ✓✓ okundu); arama |
| 06 | **Yeni mesaj** | Alıcının sistemde kayıtlı olup olmadığının anlık kontrolü; gönderen oturumdan, tarih sunucudan alınır; etiket seçimi |
| 07 | **Mesaj detayı** | Açılınca okundu işaretlenir; okunmadı yap, yanıtla (alıntılı) ve ilet; klavye kısayolları (R, F, U, S, Delete) |
| 08 | **Taslaklar** | Kaydet (Ctrl+S), listele, düzenle, gönder, sil; taslak alıcıya görünmez |
| 09 | **Yıldızlı mesajlar** | AJAX ile sayfa yenilenmeden yıldızlama; kişiye özel; ayrı liste ve dinamik sayaç |
| 10 | **Çöp kutusu** | Soft delete; geri yükleme; kalıcı silme; çöp kutusunu boşaltma; bir kullanıcının silmesi diğerini etkilemez |
| 11 | **Etiketler** | 6 standart etiket ve özel etiketler için ikon ve renk; kişiye özel etiket atama; etikete göre listeleme; toplu etiketleme |
| 12 | **Profil yönetimi** | Bilgi güncelleme; profil fotoğrafı yükleme (dosya içeriği doğrulanır); şifre değiştirme; dinamik navbar |
| 13 | **Şifre sıfırlama** | Identity token'lı link; 30 dakika geçerlilik; tek kullanımlık; kayıtlı e-postaların dışarıdan anlaşılmasına karşı koruma |
| 14 | **Dashboard** | 6 sayaç kutusu; son 7 günün gelen ve giden trafiği (Chart.js); okunma oranı; etiket dağılımı; son mesajlar |
| 15 | **Özel hata sayfaları** | 401, 403, 404 ve 500 için temalı sayfalar; doğru HTTP durum kodu; hata ayrıntıları sadece log'a yazılır |
| 16 | **Arayüz ve kod standartları** | Layout, Partial View, ViewComponent, ViewModel; async/LINQ; sunucu taraflı doğrulama; CSRF; statik veri yok |

---

## 🗂 Mimari ve Klasör Yapısı

```
MYAcademy_IdentityEmail/
├── Context/            EmailContext (IdentityDbContext<AppUser>)
├── Controllers/        Register, ConfirmMail, Login, Password, Message,
│                       Dashboard, Profile, ErrorPages, Home
├── Data/               CategorySeeder (standart etiketler + birleştirme)
├── Entities/           AppUser, Message, Category
├── Helpers/            MailDisplayHelper (avatar, tarih, etiket rengi ve ikonu)
├── Migrations/         mig1 … mig6
├── Models/             ViewModel'ler (Inbox, Sendbox, CreateMessage, Dashboard…)
├── Services/           EmailService, EmailTemplates, VerificationCodeService,
│                       MailStatsService
├── Settings/           EmailSettings (IOptions)
├── Validations/        TurkishIdentityErrorDescriber
├── ViewComponents/     Navbar, Sidebar, Style, Scripts
├── Views/
│   ├── MessageLayout/  Uygulama içi layout (sidebar + navbar)
│   ├── Shared/         _AuthLayout, _AuthAlerts, _MailToast, _LabelMenu
│   └── ...
└── wwwroot/
    ├── css/            auth.css, mail.css, error.css
    └── js/             mail-list.js, star.js
```

**Üç layout var:**
- `MessageLayout`: Uygulama içi sayfalar (sidebar ve navbar ile)
- `_AuthLayout`: Kayıt, giriş, doğrulama ve şifre sıfırlama ekranları
- `ErrorPages/Error`: Bağımsız hata sayfaları

---

## 💡 Tasarım Kararları

### Mesajlar kişiye özel durum taşır
Her mesaj veritabanında **tek satır** olarak durur ve hem gönderene hem alıcıya aittir. Bir tarafın yaptığı işlemin diğerini etkilememesi için her durum **iki ayrı kolonda** tutulur:

| Durum | Gönderen tarafı | Alıcı tarafı |
|---|---|---|
| Yıldız | `IsStarredBySender` | `IsStarredByReceiver` |
| Etiket | `CategoryId` | `ReceiverCategoryId` |
| Çöp kutusu | `SenderDeletedAt` | `ReceiverDeletedAt` |
| Kalıcı silme | `IsPurgedBySender` | `IsPurgedByReceiver` |

Satır veritabanından **ancak iki taraf da kalıcı olarak sildiğinde** gerçekten silinir.

### Taslaklar aynı tabloda tutulur
`IsDraft` bayrağı kullanılır. Taslak gönderildiğinde **aynı kayıt** gönderilmiş mesaja dönüşür. Bütün sorgular `!IsDraft` filtresi içerdiği için taslaklar alıcıya hiçbir zaman görünmez.

### İstatistikler tek yerden hesaplanır
`IMailStatsService` sidebar, profil ve dashboard için ortak sayıları hesaplar. Böylece bir sayı her sayfada aynı kuralla üretilir.

---

## 🔒 Güvenlik

- **CSRF:** Global `AutoValidateAntiforgeryToken` filtresi var; POST action'larının hepsinde ayrıca `[ValidateAntiForgeryToken]` kullanılıyor. AJAX istekleri token'ı header ile gönderir.
- **Yetkilendirme:** Varsayılan olarak her sayfa giriş ister (global `AuthorizeFilter`); herkese açık sayfalar `[AllowAnonymous]` ile işaretlidir.
- **Veri erişimi:** Her sorgu oturumdaki kullanıcıya göre filtrelenir. Başkasının mesajına erişmeye çalışan 404 alır; mesajın var olup olmadığı bile anlaşılmaz.
- **Over-posting:** Formlar entity yerine ViewModel'e bağlanır. Gönderen ve tarih gibi alanlar formdan alınmaz.
- **Gizli bilgiler:** SMTP bilgileri User Secrets'ta durur. Bağlantı cümlesi `appsettings.json` içindedir, kodda değildir.
- **Oturum çerezi:** `HttpOnly`, `Secure` (canlı ortamda) ve `SameSite=Lax`.
- **Hesap kilidi:** 5 hatalı girişte 5 dakika kilit. Doğrulanmamış hesaplardaki hatalı şifre denemeleri de sayılır.
- **Dosya yükleme:** Uzantı ve boyut kontrol edilir, ayrıca dosyanın ilk baytlarına bakılarak gerçekten resim olup olmadığı doğrulanır. Dosya adını sistem rastgele üretir.
- **XSS:** Razor çıktıları otomatik encode edilir; e-posta şablonlarındaki kullanıcı girdileri de `HtmlEncode` ile işlenir.
- **Kayıtlı e-postaların gizlenmesi:** Şifre sıfırlama ve kod gönderme ekranları, e-postanın kayıtlı olup olmadığından bağımsız olarak aynı yanıtı verir.
- **Açık yönlendirme (open redirect):** `ReturnUrl` adresine yalnızca `Url.IsLocalUrl` ile doğrulanmış site içi adreslerde yönlendirilir.
- **Güvenlik başlıkları:** `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`

---

## 🧱 Veritabanı Migration'ları

| Migration | İçerik |
|---|---|
| `mig1` | Identity tabloları, Messages, Categories |
| `mig2_EmailVerification` | Doğrulama kodu süresi ve hatalı deneme sayacı |
| `mig3_Drafts` | `IsDraft` |
| `mig4_StarredMessages` | Kişiye özel yıldız kolonları |
| `mig5_Trash` | Kişiye özel soft delete ve kalıcı silme kolonları |
| `mig6_PersonalLabels` | `ReceiverCategoryId` (alıcının etiketi) |

---

## 👤 Geliştirici

**Ümit Bahçivan** — MYAcademy ASP.NET Core Identity Case Çalışması
