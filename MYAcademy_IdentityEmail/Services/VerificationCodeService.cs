using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Services
{
    public class VerificationCodeService : IVerificationCodeService
    {
        private const int CodeLifetimeMinutes = 5;   // Kodun geçerlilik süresi
        private const int ResendCooldownSeconds = 60; // İki gönderim arası bekleme
        private const int MaxAttempts = 5;            // Kaba kuvvet (brute-force) koruması

        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;

        public VerificationCodeService(UserManager<AppUser> userManager, IEmailService emailService)
        {
            _userManager = userManager;
            _emailService = emailService;
        }

        public int ExpireMinutes => CodeLifetimeMinutes;

        public async Task SendNewCodeAsync(AppUser user)
        {
            int code = RandomNumberGenerator.GetInt32(100000, 1000000);

            user.ValidCode = code;
            user.ValidCodeExpireDate = DateTime.UtcNow.AddMinutes(CodeLifetimeMinutes);
            user.ValidCodeFailCount = 0;
            await _userManager.UpdateAsync(user);

            string adSoyad = $"{user.Name} {user.Surname}";
            var (html, text) = EmailTemplates.VerificationCode(adSoyad, code, CodeLifetimeMinutes);

            await _emailService.SendAsync(user.Email!, adSoyad, $"Postane doğrulama kodun: {code}", html, text);
        }

        public async Task<VerifyResult> VerifyAsync(AppUser user, string code)
        {
            if (user.EmailConfirmed)
                return new VerifyResult(VerifyStatus.AlreadyConfirmed);

            if (user.ValidCode is null || user.ValidCodeExpireDate is null)
                return new VerifyResult(VerifyStatus.NoActiveCode);

            if (DateTime.UtcNow > user.ValidCodeExpireDate)
                return new VerifyResult(VerifyStatus.Expired);

            if (!int.TryParse(code, out int entered) || entered != user.ValidCode)
            {
                user.ValidCodeFailCount++;

                if (user.ValidCodeFailCount >= MaxAttempts)
                {
                    // Çok fazla hatalı deneme → kod iptal, yeni kod istenmeli
                    user.ValidCode = null;
                    user.ValidCodeExpireDate = null;
                    await _userManager.UpdateAsync(user);
                    return new VerifyResult(VerifyStatus.TooManyAttempts);
                }

                await _userManager.UpdateAsync(user);
                return new VerifyResult(VerifyStatus.Wrong, MaxAttempts - user.ValidCodeFailCount);
            }

            // Doğru kod → hesabı onayla, kodu temizle
            user.EmailConfirmed = true;
            user.ValidCode = null;
            user.ValidCodeExpireDate = null;
            user.ValidCodeFailCount = 0;
            await _userManager.UpdateAsync(user);

            return new VerifyResult(VerifyStatus.Success);
        }

        public int GetRemainingSeconds(AppUser user)
        {
            if (user.ValidCodeExpireDate is null) return 0;
            var seconds = (user.ValidCodeExpireDate.Value - DateTime.UtcNow).TotalSeconds;
            return seconds > 0 ? (int)Math.Ceiling(seconds) : 0;
        }

        public int GetResendWaitSeconds(AppUser user)
        {
            if (user.ValidCodeExpireDate is null) return 0;
            var sentAt = user.ValidCodeExpireDate.Value.AddMinutes(-CodeLifetimeMinutes);
            var wait = ResendCooldownSeconds - (DateTime.UtcNow - sentAt).TotalSeconds;
            return wait > 0 ? (int)Math.Ceiling(wait) : 0;
        }
    }
}
