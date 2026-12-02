using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    // =========================================================================
    // CASE 13 — Şifre sıfırlama
    // Akış: E-posta gir → Identity token'lı link maile gider → Linkle yeni şifre
    // =========================================================================
    [AllowAnonymous]
    public class PasswordController : Controller
    {
        public const int LinkLifetimeMinutes = 30;            // Program.cs'teki TokenLifespan ile aynı
        private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;
        private readonly IMemoryCache _cache;
        private readonly ILogger<PasswordController> _logger;
        private readonly IWebHostEnvironment _env;

        public PasswordController(UserManager<AppUser> userManager, IEmailService emailService,
                                  IMemoryCache cache, ILogger<PasswordController> logger, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _emailService = emailService;
            _cache = cache;
            _logger = logger;
            _env = env;
        }

        // SADECE geliştirme ortamında: mail neden gitmedi, ekranda göster (canlıda asla gösterilmez)
        private void DevHint(string message)
        {
            if (_env.IsDevelopment())
                TempData["AuthWarning"] = "🛠 [Sadece geliştirme ortamında görünür] " + message;
        }

        // 1) "Şifremi unuttum" formu
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            // Aynı adrese 60 sn içinde tekrar link gönderme (spam / kötüye kullanım koruması)
            var cacheKey = "pwreset:" + email.ToUpperInvariant();
            if (_cache.TryGetValue(cacheKey, out _))
            {
                TempData["AuthWarning"] = "Az önce bir bağlantı istendi. Yenisini istemeden önce 1 dakika bekle.";
                return RedirectToAction(nameof(ForgotPasswordConfirmation));
            }
            _cache.Set(cacheKey, true, ResendCooldown);

            var user = await _userManager.FindByEmailAsync(email);

            // Kullanıcı yoksa ya da e-postası doğrulanmamışsa da AYNI sayfayı gösteririz:
            // böylece "bu e-posta sistemde kayıtlı mı?" bilgisi dışarı sızmaz.
            if (user != null && user.EmailConfirmed)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var encoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)); // URL'de güvenle taşınsın

                var link = Url.Action(nameof(ResetPassword), "Password",
                    new { userId = user.Id, token = encoded }, Request.Scheme)!;

                try
                {
                    var adSoyad = $"{user.Name} {user.Surname}";
                    var (html, text) = EmailTemplates.PasswordReset(adSoyad, link, LinkLifetimeMinutes);
                    await _emailService.SendAsync(user.Email!, adSoyad, "Postane şifre sıfırlama", html, text);
                    _logger.LogInformation("Şifre sıfırlama linki gönderildi: {User}", user.UserName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Şifre sıfırlama e-postası gönderilemedi: {Email}", email);
                    DevHint("Mail gönderilemedi (SMTP hatası): " + ex.Message);
                }
            }
            else if (user == null)
            {
                _logger.LogWarning("Şifre sıfırlama: bu e-postayla kullanıcı yok: {Email}", email);
                DevHint("Bu e-posta adresiyle kayıtlı kullanıcı bulunamadı, mail gönderilmedi.");
            }
            else
            {
                _logger.LogWarning("Şifre sıfırlama: e-postası doğrulanmamış kullanıcı: {Email}", email);
                DevHint("Bu hesabın e-postası doğrulanmamış (EmailConfirmed = 0), bu yüzden sıfırlama maili gönderilmedi. Önce giriş yapıp kodla doğrula.");
            }

            TempData["ResetEmail"] = email;
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        // 2) "Mailini kontrol et" sayfası
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            ViewBag.Email = TempData["ResetEmail"] as string;
            ViewBag.Minutes = LinkLifetimeMinutes;
            return View();
        }

        // 3) Maildeki link buraya gelir
        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? userId, string? token)
        {
            var user = await FindUserForTokenAsync(userId, token);
            if (user == null)
                return View("ResetPasswordInvalid");

            return View(new ResetPasswordViewModel { UserId = userId!, Token = token! });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByIdAsync(model.UserId);
            var rawToken = DecodeToken(model.Token);
            if (user == null || rawToken == null)
                return View("ResetPasswordInvalid");

            // Token'ı doğrular + şifre politikasını uygular + güvenlik damgasını yeniler
            // (damga yenilenince bu link bir daha kullanılamaz → TEK KULLANIMLIK)
            var result = await _userManager.ResetPasswordAsync(user, rawToken, model.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "InvalidToken"))
                    return View("ResetPasswordInvalid");

                foreach (var e in result.Errors)
                    ModelState.AddModelError(nameof(model.NewPassword), e.Description);
                return View(model);
            }

            // Hatalı giriş yüzünden kilitlenmiş hesap da açılsın
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            _logger.LogInformation("Şifre sıfırlandı: {User}", user.UserName);
            TempData["AuthSuccess"] = "Şifren yenilendi 🔐 Yeni şifrenle giriş yapabilirsin.";
            return RedirectToAction("SignIn", "Login");
        }

        // ---------------------------------------------------------------------
        private async Task<AppUser?> FindUserForTokenAsync(string? userId, string? token)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(token)) return null;

            var user = await _userManager.FindByIdAsync(userId);
            var rawToken = DecodeToken(token);
            if (user == null || rawToken == null) return null;

            // Formu göstermeden ÖNCE linkin geçerli olduğunu (süresi dolmamış, kullanılmamış) kontrol et
            bool valid = await _userManager.VerifyUserTokenAsync(user,
                _userManager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<AppUser>.ResetPasswordTokenPurpose, rawToken);

            return valid ? user : null;
        }

        private static string? DecodeToken(string token)
        {
            try { return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token)); }
            catch (FormatException) { return null; }
        }
    }
}
