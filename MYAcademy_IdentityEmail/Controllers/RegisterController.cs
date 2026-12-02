using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous] // Giriş yapmadan erişilebilir
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IVerificationCodeService _codeService;
        private readonly ILogger<RegisterController> _logger;

        public RegisterController(UserManager<AppUser> userManager, IVerificationCodeService codeService, ILogger<RegisterController> logger)
        {
            _userManager = userManager;
            _codeService = codeService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            return View(new UserRegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SignUp(UserRegisterViewModel model)
        {
            // 1) Sunucu taraflı validasyon
            if (!ModelState.IsValid)
                return View(model);

            // 2) Kullanıcıyı oluştur (EmailConfirmed = false olarak başlar)
            var appUser = new AppUser
            {
                Name = model.Name.Trim(),
                Surname = model.Surname.Trim(),
                Email = model.Email.Trim(),
                UserName = model.UserName.Trim()
            };

            var result = await _userManager.CreateAsync(appUser, model.Password);

            // 3) Identity hatalarını ilgili alanın altına yaz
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

            // 4) Doğrulama kodunu gönder → kod giriş ekranına yönlendir
            try
            {
                await _codeService.SendNewCodeAsync(appUser);
                TempData["AuthSuccess"] = "Hesabın oluşturuldu! E-postana gelen 6 haneli kodu gir.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrulama e-postası gönderilemedi: {Email}", appUser.Email);
                TempData["AuthWarning"] = "Hesabın oluşturuldu ancak doğrulama e-postası gönderilemedi. Birazdan \"Kodu yeniden gönder\" ile tekrar dene.";
            }

            TempData["ConfirmEmail"] = appUser.Email;
            return RedirectToAction("Index", "ConfirmMail");
        }
    }
}
