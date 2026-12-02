using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous] // Giriş yapmadan erişilebilir
    public class ConfirmMailController : Controller
    {
        private const string EmailKey = "ConfirmEmail";

        private readonly UserManager<AppUser> _userManager;
        private readonly IVerificationCodeService _codeService;
        private readonly ILogger<ConfirmMailController> _logger;

        public ConfirmMailController(UserManager<AppUser> userManager, IVerificationCodeService codeService, ILogger<ConfirmMailController> logger)
        {
            _userManager = userManager;
            _codeService = codeService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // E-posta adresi URL'de taşınmaz; TempData'da tutulur
            var email = TempData.Peek(EmailKey) as string;
            var model = new ConfirmMailViewModel { Email = email ?? string.Empty };

            if (email != null)
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user?.EmailConfirmed == true)
                {
                    TempData.Remove(EmailKey);
                    TempData["AuthSuccess"] = "E-posta adresin zaten doğrulanmış. Giriş yapabilirsin.";
                    return RedirectToAction("SignIn", "Login");
                }
                FillTimers(user);
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ConfirmMailViewModel model)
        {
            TempData[EmailKey] = model.Email;
            var user = string.IsNullOrWhiteSpace(model.Email) ? null : await _userManager.FindByEmailAsync(model.Email);

            if (!ModelState.IsValid)
            {
                FillTimers(user);
                return View(model);
            }

            if (user == null)
            {
                // Hangi e-postanın kayıtlı olduğunu ele vermemek için genel mesaj
                ModelState.AddModelError(string.Empty, "Kod hatalı veya süresi dolmuş.");
                return View(model);
            }

            var result = await _codeService.VerifyAsync(user, model.Code);

            switch (result.Status)
            {
                case VerifyStatus.Success:
                case VerifyStatus.AlreadyConfirmed:
                    TempData.Remove(EmailKey);
                    TempData["AuthSuccess"] = "E-posta adresin doğrulandı 🎉 Artık giriş yapabilirsin.";
                    return RedirectToAction("SignIn", "Login");

                case VerifyStatus.Expired:
                    ModelState.AddModelError(nameof(model.Code), "Kodun süresi doldu. Yeni bir kod iste.");
                    break;

                case VerifyStatus.NoActiveCode:
                    ModelState.AddModelError(nameof(model.Code), "Aktif bir kodun yok. Yeni bir kod iste.");
                    break;

                case VerifyStatus.TooManyAttempts:
                    ModelState.AddModelError(nameof(model.Code), "Çok fazla hatalı deneme yaptın. Güvenliğin için kod iptal edildi, yeni kod iste.");
                    break;

                case VerifyStatus.Wrong:
                    ModelState.AddModelError(nameof(model.Code), $"Kod hatalı. Kalan deneme hakkın: {result.RemainingAttempts}");
                    break;
            }

            model.Code = string.Empty;
            FillTimers(user);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resend(string email)
        {
            TempData[EmailKey] = email;
            var user = string.IsNullOrWhiteSpace(email) ? null : await _userManager.FindByEmailAsync(email);

            if (user == null || user.EmailConfirmed)
            {
                // Kayıtlı olup olmadığını ele vermeyen genel mesaj
                TempData["AuthSuccess"] = "Bu adres kayıtlıysa ve doğrulanmamışsa yeni kod gönderildi.";
                return RedirectToAction(nameof(Index));
            }

            int wait = _codeService.GetResendWaitSeconds(user);
            if (wait > 0)
            {
                TempData["AuthWarning"] = $"Yeni kod isteyebilmek için {wait} saniye beklemelisin.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                await _codeService.SendNewCodeAsync(user);
                TempData["AuthSuccess"] = "Yeni doğrulama kodu e-postana gönderildi.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrulama kodu yeniden gönderilemedi: {Email}", email);
                TempData["AuthWarning"] = "E-posta gönderilemedi. Lütfen biraz sonra tekrar dene.";
            }

            return RedirectToAction(nameof(Index));
        }

        private void FillTimers(AppUser? user)
        {
            ViewBag.RemainingSeconds = user == null ? 0 : _codeService.GetRemainingSeconds(user);
            ViewBag.ResendWaitSeconds = user == null ? 0 : _codeService.GetResendWaitSeconds(user);
            ViewBag.ExpireMinutes = _codeService.ExpireMinutes;
        }
    }
}
