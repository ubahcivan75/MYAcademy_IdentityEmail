using MailKit;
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
        private readonly UserManager<AppUser>? _userManager;

        public RegisterController(UserManager<AppUser>? userManager)
        {
            _userManager = userManager;
        }

        public IActionResult SingUp()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> SingUp(UserRegisterViewModel userRegisterViewModel)
        {
            Random random=new Random();
            int validationCode = random.Next(100000, 1000000);

            AppUser appUser = new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                Email = userRegisterViewModel.Email,
                UserName = userRegisterViewModel.UserName,
                ValidCode = validationCode
            };
            var result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password);

            if (result.Succeeded)
            {
                MimeMessage mimeMessage = new MimeMessage();

                MailboxAddress mailboxAddressFrom = new MailboxAddress("Identity Postane", "ubahcivan@gmail.com");
                mimeMessage.From.Add(mailboxAddressFrom);

                MailboxAddress mailboxAddressTo = new MailboxAddress(userRegisterViewModel.Name + " " + userRegisterViewModel.Surname, userRegisterViewModel.Email);
                mimeMessage.To.Add(mailboxAddressTo);

                mimeMessage.Subject = "Doğrulama Kodu";

                var bodyBuilder = new BodyBuilder();

                string adSoyad = userRegisterViewModel.Name + " " + userRegisterViewModel.Surname;

                // HTML göstermeyen mail programları için yedek
                bodyBuilder.TextBody = $"Merhaba {adSoyad},\nDoğrulama Kodunuz: {validationCode}\nBu kodu kimseyle paylaşmayın.";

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

                SmtpClient smtpClient = new SmtpClient();
                smtpClient.Connect("smtp.gmail.com", 587, false);
                smtpClient.Authenticate("ubahcivan@gmail.com", "qlzx yfaq cqmu guul");
                smtpClient.Send(mimeMessage);
                smtpClient.Disconnect(true);

                return RedirectToAction("SignIn", "Login");
            }
            return View();
        }
    }
}
