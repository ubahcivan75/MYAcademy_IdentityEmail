namespace MYAcademy_IdentityEmail.Services
{
    /// <summary>Uygulamanın gönderdiği e-postaların HTML şablonları.</summary>
    public static class EmailTemplates
    {
        public static (string Html, string Text) VerificationCode(string adSoyad, int code, int expireMinutes)
        {
            string text = $"Merhaba {adSoyad},\nDoğrulama kodunuz: {code}\nKod {expireMinutes} dakika geçerlidir. Bu kodu kimseyle paylaşmayın.";

            // Kullanıcı girdisi HTML içine yazılmadan önce encode edilir (HTML enjeksiyonuna karşı)
            string safeName = System.Net.WebUtility.HtmlEncode(adSoyad);

            string html = $"""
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
                  <h1 style="margin:0 0 12px;font-size:22px;">Hoş geldin, {safeName} 👋</h1>
                  <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:#4F4C45;">
                    Hesabını oluşturduğun için teşekkürler! Kaydını tamamlamak için
                    aşağıdaki doğrulama kodunu kullan.
                  </p>

                  <!-- Kod kutusu -->
                  <div style="background:#F1F6F2;border:2px dashed #9DBBA4;border-radius:10px;padding:20px;text-align:center;">
                    <div style="font-size:12px;color:#8A857B;letter-spacing:2px;text-transform:uppercase;margin-bottom:8px;">Doğrulama Kodun</div>
                    <div style="font-size:36px;font-weight:700;letter-spacing:10px;color:#4D7A5B;font-family:Consolas,monospace;">{code}</div>
                  </div>

                  <p style="margin:20px 0 0;font-size:14px;line-height:1.6;color:#B2643A;background:#FBEADF;border-radius:8px;padding:10px 14px;">
                    ⏱ Bu kod <strong>{expireMinutes} dakika</strong> geçerlidir.
                  </p>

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

            return (html, text);
        }

        // CASE 13 — Şifre sıfırlama bağlantısı
        public static (string Html, string Text) PasswordReset(string adSoyad, string link, int expireMinutes)
        {
            string text = $"Merhaba {adSoyad},\nŞifreni sıfırlamak için şu bağlantıyı aç (bağlantı {expireMinutes} dakika geçerlidir ve tek kullanımlıktır):\n{link}\nBu isteği sen yapmadıysan bu e-postayı görmezden gel; şifren değişmez.";

            string safeName = System.Net.WebUtility.HtmlEncode(adSoyad);
            string safeLink = System.Net.WebUtility.HtmlEncode(link);

            string html = $"""
        <!DOCTYPE html>
        <html lang="tr">
        <head><meta charset="UTF-8"></head>
        <body style="margin:0;padding:0;background:#F6F4EF;font-family:Segoe UI,Arial,sans-serif;">
          <table width="100%" cellpadding="0" cellspacing="0" style="background:#F6F4EF;padding:40px 16px;">
            <tr><td align="center">
              <table width="480" cellpadding="0" cellspacing="0" style="max-width:480px;width:100%;background:#FFFFFF;border:1px solid #E3DED3;border-radius:12px;overflow:hidden;">

                <tr><td style="background:#D97B4A;padding:24px 32px;">
                  <span style="color:#FFFFFF;font-size:20px;font-weight:700;">🔐 Postane</span><br>
                  <span style="color:#FBEADF;font-size:12px;">Şifre sıfırlama isteği</span>
                </td></tr>

                <tr><td style="padding:32px;color:#2A2925;">
                  <h1 style="margin:0 0 12px;font-size:22px;">Merhaba {safeName},</h1>
                  <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:#4F4C45;">
                    Hesabın için bir şifre sıfırlama isteği aldık. Yeni şifreni belirlemek için aşağıdaki butona tıkla.
                  </p>

                  <table cellpadding="0" cellspacing="0" style="margin:0 auto;"><tr><td style="border-radius:999px;background:#4D7A5B;">
                    <a href="{safeLink}" style="display:inline-block;padding:14px 32px;color:#FFFFFF;font-size:15px;font-weight:700;text-decoration:none;border-radius:999px;">Şifremi Sıfırla</a>
                  </td></tr></table>

                  <p style="margin:24px 0 0;font-size:14px;line-height:1.6;color:#B2643A;background:#FBEADF;border-radius:8px;padding:10px 14px;">
                    ⏱ Bu bağlantı <strong>{expireMinutes} dakika</strong> geçerlidir ve <strong>yalnızca bir kez</strong> kullanılabilir.
                  </p>

                  <p style="margin:20px 0 0;font-size:12px;line-height:1.6;color:#8A857B;word-break:break-all;">
                    Buton çalışmazsa bu adresi tarayıcına kopyala:<br>
                    <a href="{safeLink}" style="color:#4D7A5B;">{safeLink}</a>
                  </p>

                  <p style="margin:20px 0 0;font-size:13px;line-height:1.6;color:#8A857B;">
                    🔒 Bu isteği sen yapmadıysan bu e-postayı görmezden gelebilirsin; şifren değişmez.
                  </p>
                </td></tr>

                <tr><td style="background:#FBFAF7;border-top:1px solid #EEEAE2;padding:16px 32px;text-align:center;font-size:12px;color:#8A857B;">
                  © {DateTime.Now.Year} Postane · Kurumsal E-posta Yönetim Sistemi
                </td></tr>

              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;

            return (html, text);
        }
    }
}
