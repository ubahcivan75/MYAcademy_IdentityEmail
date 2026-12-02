using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Data;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Services;
using MYAcademy_IdentityEmail.Settings;
using MYAcademy_IdentityEmail.Validations;

var builder = WebApplication.CreateBuilder(args);
// CASE 16 — Bağlantı cümlesi appsettings.json → "ConnectionStrings:DefaultConnection"
builder.Services.AddDbContext<EmailContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        // SQL Server Express'in eski uyumluluk seviyesinde OPENJSON yok → ids.Contains(...) "IN (...)" olarak üretilsin
        sql => sql.UseCompatibilityLevel(120)));

// CASE 01 — Identity şifre politikası + Türkçe hata mesajları
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // Şifre kuralları (kayıt ekranındaki kural listesiyle birebir aynı)
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 4;

    // Aynı e-posta ile ikinci hesap açılamaz
    options.User.RequireUniqueEmail = true;

    // CASE 02 — E-postası doğrulanmamış kullanıcı giriş yapamaz
    options.SignIn.RequireConfirmedEmail = true;

    // CASE 03 — Başarısız giriş sınırı: 5 hatalı denemede hesap 5 dakika kilitlenir
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<EmailContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>()
.AddDefaultTokenProviders();

// CASE 02 — SMTP ayarları (şifre User Secrets'tan gelir) + e-posta servisleri
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IVerificationCodeService, VerificationCodeService>();

// CASE 14 — Kullanıcıya özel istatistikler (dashboard, sidebar, profil ortak kullanır)
builder.Services.AddScoped<IMailStatsService, MailStatsService>();

// CASE 13 — Şifre sıfırlama linki (Identity token'ı) 30 dakika geçerli
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(30));

// CASE 13 — "60 sn'de bir link" sınırı için bellek içi önbellek
builder.Services.AddMemoryCache();

// CASE 03 — Oturum çerezi (cookie) ayarları
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login/SignIn";             // Giriş yapmamış kullanıcı buraya yönlenir
    options.LogoutPath = "/Login/LogOut";
    options.AccessDeniedPath = "/ErrorPages/Page403"; // Yetkisiz erişim
    options.Cookie.Name = "Postane.Auth";
    options.Cookie.HttpOnly = true;                   // JavaScript çereze erişemez (XSS'e karşı)
    // Canlıda sadece HTTPS; geliştirmede "http" profiliyle de giriş yapılabilsin
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;       // CSRF'e karşı ek katman
    options.ExpireTimeSpan = TimeSpan.FromDays(14);   // "Beni hatırla" seçiliyse 14 gün
    options.SlidingExpiration = true;                 // Aktif kullanıcının süresi yenilenir

    // CASE 15 — AJAX (fetch) isteklerinde giriş sayfasına yönlendirmek yerine 401 / 403 döndür
    static bool IsAjax(HttpRequest r) => r.Headers.XRequestedWith == "XMLHttpRequest";
    options.Events.OnRedirectToLogin = ctx =>
    {
        if (IsAjax(ctx.Request)) ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (IsAjax(ctx.Request)) ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        else ctx.Response.Redirect(ctx.RedirectUri);
        return Task.CompletedTask;
    };
});

// CASE 03 + 16 — Varsayılan olarak HER sayfa giriş ister ([AllowAnonymous] olanlar hariç)
//                ve HER POST isteğinde CSRF token'ı doğrulanır.
builder.Services.AddControllersWithViews(options =>
{
    var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    options.Filters.Add(new AuthorizeFilter(policy));
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

// CASE 11 — Standart etiketleri (İş, Kişisel, Önemli, Eğitim, Finans, Diğer) hazırla
await CategorySeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/ErrorPages/Page500");   // CASE 15 — yakalanmayan hatalar → özel 500 sayfası
    app.UseHsts();
}

app.UseHttpsRedirection();

// CASE 16 — Temel güvenlik başlıkları (her yanıta eklenir)
app.Use(async (context, next) =>
{
    var h = context.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";                       // Tarayıcı dosya türünü tahmin etmesin
    h["X-Frame-Options"] = "DENY";                                 // Site başka bir sayfada iframe'e gömülemesin (clickjacking)
    h["Referrer-Policy"] = "strict-origin-when-cross-origin";      // Dış sitelere tam adres (ör. sıfırlama linki) gitmesin
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

// CASE 15 — 400/401/403/404… gibi durum kodları → özel sayfa (adres çubuğu değişmez, kod korunur)
app.UseStatusCodePagesWithReExecute("/ErrorPages/Page{0}");

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
