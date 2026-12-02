using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Controllers
{
    public class LoginController : Controller
    {
        private const string GenericError = "Kullanıcı adı veya şifre hatalı.";

        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly ILogger<LoginController> _logger;

        public LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager, ILogger<LoginController> logger)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult SignIn(string? returnUrl = null)
        {
            // Zaten giriş yapmışsa tekrar giriş ekranı gösterme
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            return View(new UserLoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignIn(UserLoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Kullanıcı adı VEYA e-posta ile giriş
            var input = model.UserName.Trim();
            var user = input.Contains('@')
                ? await _userManager.FindByEmailAsync(input)
                : await _userManager.FindByNameAsync(input);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, GenericError);
                return View(model);
            }

            // lockoutOnFailure: true → her hatalı şifre sayılır, 5. hatada hesap kilitlenir
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                _logger.LogInformation("Kullanıcı giriş yaptı: {User}", user.UserName);

                // Open-redirect koruması: sadece kendi sitemizdeki adreslere dön
                if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    return LocalRedirect(model.ReturnUrl);

                return RedirectToAction("Index", "Dashboard");   // CASE 14: girişten sonra dashboard
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, LockoutMessage(user));
                return View(model);
            }

            // Doğrulanmamış hesap (Case 02). Identity bu durumda şifreyi kontrol etmeden döner,
            // bu yüzden şifreyi biz kontrol ediyor ve hatalı denemeyi kilit sayacına ekliyoruz.
            if (result.IsNotAllowed)
            {
                if (await _userManager.IsLockedOutAsync(user))
                {
                    ModelState.AddModelError(string.Empty, LockoutMessage(user));
                    return View(model);
                }

                if (await _userManager.CheckPasswordAsync(user, model.Password))
                {
                    await _userManager.ResetAccessFailedCountAsync(user);
                    TempData["ConfirmEmail"] = user.Email;
                    TempData["AuthWarning"] = "Giriş yapabilmek için önce e-posta adresini doğrulamalısın.";
                    return RedirectToAction("Index", "ConfirmMail");
                }

                await _userManager.AccessFailedAsync(user);
            }

            // Kilide az kaldıysa kullanıcıyı uyar
            int left = _userManager.Options.Lockout.MaxFailedAccessAttempts - await _userManager.GetAccessFailedCountAsync(user);
            ModelState.AddModelError(string.Empty, left is > 0 and <= 2
                ? $"{GenericError} {left} deneme hakkın kaldı, sonra hesabın geçici olarak kilitlenecek."
                : GenericError);

            return View(model);
        }

        // Güvenli çıkış: sadece POST + CSRF token ile (bir link/resim ile kullanıcıyı çıkış yaptıramazlar)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogOut()
        {
            await _signInManager.SignOutAsync();
            TempData["AuthSuccess"] = "Güvenli bir şekilde çıkış yaptın. Görüşmek üzere 👋";
            return RedirectToAction(nameof(SignIn));
        }

        private string LockoutMessage(AppUser user)
        {
            var minutes = user.LockoutEnd.HasValue
                ? Math.Max(1, (int)Math.Ceiling((user.LockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes))
                : (int)_userManager.Options.Lockout.DefaultLockoutTimeSpan.TotalMinutes;
            return $"Çok fazla hatalı deneme yapıldı. Güvenliğin için hesabın {minutes} dakika kilitlendi.";
        }
    }
}
