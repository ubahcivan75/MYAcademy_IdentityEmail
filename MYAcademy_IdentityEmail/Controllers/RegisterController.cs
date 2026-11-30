using System.Security.Cryptography;
using MailKit.Net.Smtp;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MimeKit;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly ILogger<RegisterController> _logger;

        public RegisterController(UserManager<AppUser> userManager, ILogger<RegisterController> logger)
        {
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult SingUp()
        {
            return View(new UserRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SingUp(UserRegisterViewModel model)
        {
            // 1) Sunucu taraflı validasyon (DataAnnotations)
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 2) Kullanıcıyı oluştur — 6 haneli kod kriptografik olarak güvenli üretilir
            int validationCode = RandomNumberGenerator.GetInt32(100000, 1000000);

            var appUser = new AppUser
            {
                Name = model.Name.Trim(),
                Surname = model.Surname.Trim(),
                Email = model.Email.Trim(),
                UserName = model.UserName.Trim(),
                ValidCode = validationCode
            };

            var result = await _userManager.CreateAsync(appUser, model.Password);

            // 3) Identity hatalarını (şifre politikası, aynı kullanıcı adı/e-posta vb.) forma bas
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var key = error.Code switch
                    {
                        var c when c.StartsWith("Password") => nameof(model.Password),
                        "DuplicateUserName" or "InvalidUserName" => nameof(model.UserName),
                        "DuplicateEmail" or "InvalidEmail" => nameof(model.Email),
                        _ => string.Empty
                    };
                    ModelState.AddModelError(key, error.Description);
                }
                return View(model);
            }

            // 4) Doğrulama kodunu gönder (Case 02'de servis + gizli SMTP ayarlarına taşınacak)
            try
            {
                await SendValidationCodeAsync(appUser, validationCode);
                TempData["AuthSuccess"] = $"Hesabın oluşturuldu! Doğrulama kodu {appUser.Email} adresine gönderildi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrulama e-postası gönderilemedi: {Email}", appUser.Email);
                TempData["AuthWarning"] = "Hesabın oluşturuldu ancak doğrulama e-postası gönderilemedi. Daha sonra yeniden gönderebilirsin.";
            }

            return RedirectToAction("SignIn", "Login");
        }

        // TODO (Case 02): Bu metot IEmailSender servisine taşınacak, SMTP bilgileri User Secrets'tan okunacak.
        private async Task SendValidationCodeAsync(AppUser user, int validationCode)
        {
            string adSoyad = user.Name + " " + user.Surname;

            var mimeMessage = new MimeMessage();
            mimeMessage.From.Add(new MailboxAddress("Identity Postane", "ubahcivan@gmail.com"));
            mimeMessage.To.Add(new MailboxAddress(adSoyad, user.Email));
            mimeMessage.Subject = "Doğrulama Kodu";

            var bodyBuilder = new BodyBuilder
            {
                TextBody = $"Merhaba {adSoyad},\nDoğrulama Kodunuz: {validationCode}\nBu kodu kimseyle paylaşmayın."
            };

            bodyBuilder.HtmlBody = $"""
    <!DOCTYPE html>
    <html lang="tr">
    <head><meta charset="UTF-8"></head>
    <body style="margin:0;padding:0;background:#F6F4EF;font-family:Segoe UI,Arial,sans-serif;">
      <table width="100%" cellpadding="0" cellspacing="0" style="background:#F6F4EF;padding:40px 16px;">
        <tr><td align="center">
          <table width="480" cellpadding="0" cellspacing="0" style="max-width:480px;width:100%;background:#FFFFFF;border:1px solid #E3DED3;border-radius:12px;overflow:hidden;">
    
            <!-- Üst bant -->
            <tr><td style="background:#4D7A5B;padding:24px 32px;">
              <span style="color:#FFFFFF;font-size:20px;font-weight:700;">✉ Postane</span><br>
              <span style="color:#E1ECE3;font-size:12px;">Kurumsal E-posta</span>
            </td></tr>
    
            <!-- İçerik -->
            <tr><td style="padding:32px;color:#2A2925;">
              <h1 style="margin:0 0 12px;font-size:22px;">Hoş geldin, {adSoyad} 👋</h1>
              <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:#4F4C45;">
                Hesabını oluşturduğun için teşekkürler! Kaydını tamamlamak için
                aşağıdaki doğrulama kodunu kullan.
              </p>
    
              <!-- Kod kutusu -->
              <div style="background:#F1F6F2;border:2px dashed #9DBBA4;border-radius:10px;padding:20px;text-align:center;">
                <div style="font-size:12px;color:#8A857B;letter-spacing:2px;text-transform:uppercase;margin-bottom:8px;">Doğrulama Kodun</div>
                <div style="font-size:36px;font-weight:700;letter-spacing:10px;color:#4D7A5B;font-family:Consolas,monospace;">{validationCode}</div>
              </div>
    
              <p style="margin:24px 0 0;font-size:13px;line-height:1.6;color:#8A857B;">
                🔒 Bu kodu kimseyle paylaşma. Bu kaydı sen yapmadıysan bu e-postayı görmezden gelebilirsin.
              </p>
            </td></tr>
    
            <!-- Alt bilgi -->
            <tr><td style="background:#FBFAF7;border-top:1px solid #EEEAE2;padding:16px 32px;text-align:center;font-size:12px;color:#8A857B;">
              © {DateTime.Now.Year} Postane · Kurumsal E-posta Yönetim Sistemi
            </td></tr>
    
          </table>
        </td></tr>
      </table>
    </body>
    </html>
    """;

            mimeMessage.Body = bodyBuilder.ToMessageBody();

            using var smtpClient = new SmtpClient();
            await smtpClient.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
            await smtpClient.AuthenticateAsync("ubahcivan@gmail.com", "qlzx yfaq cqmu guul");
            await smtpClient.SendAsync(mimeMessage);
            await smtpClient.DisconnectAsync(true);
        }
    }
}
