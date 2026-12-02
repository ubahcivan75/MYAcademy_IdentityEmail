using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    // =========================================================================
    // CASE 15 — Özel hata sayfaları (401, 403, 404, 500 + diğerleri)
    // Program.cs:
    //   app.UseExceptionHandler("/ErrorPages/Page500")                  → yakalanmayan hata
    //   app.UseStatusCodePagesWithReExecute("/ErrorPages/Page{0}")      → 400/401/403/404...
    // ReExecute adres çubuğunu DEĞİŞTİRMEZ ve orijinal durum kodunu korur.
    // =========================================================================
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]   // POST isteğinde oluşan hata da (ör. 400) bu sayfaya re-execute edilebilir
    public class ErrorPagesController : Controller
    {
        private readonly ILogger<ErrorPagesController> _logger;
        private readonly IWebHostEnvironment _env;

        public ErrorPagesController(ILogger<ErrorPagesController> logger, IWebHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        // Tek action tüm kodları karşılar: /ErrorPages/Page401, /Page403, /Page404, /Page500, /Page400 ...
        [Route("ErrorPages/Page{code:int}")]
        public IActionResult Page(int code)
        {
            if (code == 500)
            {
                // Hatanın ayrıntısı LOG'a yazılır, kullanıcıya ASLA gösterilmez (bilgi sızıntısı olmasın)
                var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
                if (feature?.Error != null)
                    _logger.LogError(feature.Error, "Yakalanmayan hata: {Path}", feature.Path);
            }
            return Show(code);
        }

        // SADECE geliştirme ortamında tasarımı görmek için: /ErrorPages/Preview/500
        public IActionResult Preview(int id)
        {
            if (!_env.IsDevelopment()) return NotFound();
            return Show(id);
        }

        // ---------------------------------------------------------------------
        private IActionResult Show(int code)
        {
            var reExecute = HttpContext.Features.Get<IStatusCodeReExecuteFeature>();
            var exception = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            var original = reExecute != null ? reExecute.OriginalPath + reExecute.OriginalQueryString : exception?.Path;

            var model = Build(code, original);
            Response.StatusCode = code;          // Tarayıcı ve arama motorları doğru kodu görsün
            return View("Error", model);
        }

        private ErrorPageViewModel Build(int code, string? originalPath)
        {
            bool auth = User.Identity?.IsAuthenticated == true;
            var home = auth ? Url.Action("Index", "Dashboard")! : Url.Action("SignIn", "Login")!;
            var login = Url.Action("SignIn", "Login", new { returnUrl = originalPath != null && Url.IsLocalUrl(originalPath) ? originalPath : null })!;

            var m = new ErrorPageViewModel
            {
                StatusCode = code,
                OriginalPath = originalPath,
                IsAuthenticated = auth,
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            };

            switch (code)
            {
                case 401:
                    m.Title = "Önce giriş yapman gerekiyor";
                    m.Message = "Bu sayfayı görüntülemek için Postane hesabınla oturum açmalısın. Giriş yaptıktan sonra seni kaldığın yere geri getireceğiz.";
                    m.Icon = "bi-person-lock"; m.Theme = "sky";
                    m.Actions.Add(new("Giriş Yap", login, "bi-box-arrow-in-right", true));
                    m.Actions.Add(new("Hesap Oluştur", Url.Action("SignUp", "Register")!, "bi-person-plus"));
                    m.Tips.AddRange(new[] { "Oturumunun süresi dolmuş olabilir.", "\"Beni hatırla\" seçeneğiyle 14 gün açık kalır." });
                    break;

                case 403:
                    m.Title = "Bu alana erişim yetkin yok";
                    m.Message = "Giriş yapmışsın ama bu sayfa ya da kaynak senin hesabına açık değil. Bunun bir hata olduğunu düşünüyorsan yöneticinle iletişime geç.";
                    m.Icon = "bi-shield-lock"; m.Theme = "lilac";
                    m.Actions.Add(new(auth ? "Dashboard'a Git" : "Giriş Yap", home, auth ? "bi-grid-1x2" : "bi-box-arrow-in-right", true));
                    if (auth) m.Actions.Add(new("Gelen Kutusu", Url.Action("Inbox", "Message")!, "bi-inbox"));
                    m.Tips.AddRange(new[] { "Başka bir kullanıcının mesajlarına erişilemez.", "Farklı bir hesapla giriş yapmış olabilirsin." });
                    break;

                case 404:
                    m.Title = "Aradığın sayfa bulunamadı";
                    m.Message = "Bu adres taşınmış, silinmiş ya da hiç var olmamış olabilir. Adresi kontrol edebilir veya aşağıdaki bağlantılarla devam edebilirsin.";
                    m.Icon = "bi-envelope-x"; m.Theme = "sage";
                    if (auth)
                    {
                        m.Actions.Add(new("Gelen Kutusuna Dön", Url.Action("Inbox", "Message")!, "bi-inbox", true));
                        m.Actions.Add(new("Dashboard'a Git", Url.Action("Index", "Dashboard")!, "bi-grid-1x2"));
                    }
                    else
                    {
                        m.Actions.Add(new("Giriş Yap", Url.Action("SignIn", "Login")!, "bi-box-arrow-in-right", true));
                    }
                    m.Tips.AddRange(new[] { "Silinen mesajlar Çöp Kutusu'nda olabilir.", "Adresteki harfleri kontrol et." });
                    break;

                case 500:
                    m.Title = "Bir şeyler ters gitti";
                    m.Message = "Sunucuda beklenmeyen bir hata oluştu. Ekibimiz bilgilendirildi. Birkaç saniye sonra tekrar deneyebilirsin.";
                    m.Icon = "bi-cone-striped"; m.Theme = "rose";
                    m.Actions.Add(new("Tekrar Dene", originalPath != null && Url.IsLocalUrl(originalPath) ? originalPath : home, "bi-arrow-clockwise", true));
                    m.Actions.Add(new(auth ? "Dashboard'a Git" : "Giriş Ekranı", home, auth ? "bi-grid-1x2" : "bi-box-arrow-in-right"));
                    m.Tips.AddRange(new[] { "Sorun devam ederse aşağıdaki hata kodunu destek ekibine ilet.", "Yazdığın mesaj varsa Taslaklar'a kaydetmeyi dene." });
                    break;

                case 400:
                    m.Title = "İstek işlenemedi";
                    m.Message = "Gönderilen istek geçersiz. Form uzun süre açık kaldıysa güvenlik anahtarının süresi dolmuş olabilir; sayfayı yenileyip tekrar dene.";
                    m.Icon = "bi-exclamation-octagon"; m.Theme = "peach";
                    m.Actions.Add(new(auth ? "Dashboard'a Git" : "Giriş Ekranı", home, auth ? "bi-grid-1x2" : "bi-box-arrow-in-right", true));
                    break;

                default:
                    m.Title = "Beklenmeyen bir durum oluştu";
                    m.Message = $"İsteğin {code} durum koduyla sonuçlandı.";
                    m.Icon = "bi-question-octagon"; m.Theme = "peach";
                    m.Actions.Add(new(auth ? "Dashboard'a Git" : "Giriş Ekranı", home, auth ? "bi-grid-1x2" : "bi-box-arrow-in-right", true));
                    break;
            }
            return m;
        }
    }
}
