using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MYAcademy_IdentityEmail.Settings;

namespace MYAcademy_IdentityEmail.Services
{
    /// <summary>MailKit + MimeKit ile gerçek e-posta gönderir. SMTP bilgileri IOptions üzerinden gelir.</summary>
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _settings = options.Value;
        }

        public async Task SendAsync(string toEmail, string toName, string subject, string htmlBody, string textBody)
        {
            if (string.IsNullOrWhiteSpace(_settings.UserName) || string.IsNullOrWhiteSpace(_settings.Password))
                throw new InvalidOperationException("SMTP ayarları eksik. 'EmailSettings' bölümünü User Secrets'a ekleyin.");

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.SenderName, string.IsNullOrWhiteSpace(_settings.SenderEmail) ? _settings.UserName : _settings.SenderEmail));
            message.To.Add(new MailboxAddress(toName, toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody, TextBody = textBody }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls);
            await client.AuthenticateAsync(_settings.UserName, _settings.Password);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
