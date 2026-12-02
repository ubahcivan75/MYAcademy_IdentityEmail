using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Services
{
    public enum VerifyStatus { Success, AlreadyConfirmed, NoActiveCode, Expired, Wrong, TooManyAttempts }

    public record VerifyResult(VerifyStatus Status, int RemainingAttempts = 0);

    public interface IVerificationCodeService
    {
        int ExpireMinutes { get; }

        /// <summary>Yeni 6 haneli kod üretir, kullanıcıya kaydeder ve e-postayla gönderir.</summary>
        Task SendNewCodeAsync(AppUser user);

        /// <summary>Girilen kodu kontrol eder; doğruysa e-postayı onaylar.</summary>
        Task<VerifyResult> VerifyAsync(AppUser user, string code);

        /// <summary>Kodun bitmesine kalan saniye (0 = süresi doldu / kod yok).</summary>
        int GetRemainingSeconds(AppUser user);

        /// <summary>Yeniden gönderim için beklenmesi gereken saniye (0 = hemen gönderilebilir).</summary>
        int GetResendWaitSeconds(AppUser user);
    }
}
