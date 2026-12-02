using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmail.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        // Ana sayfa: giriş yapmışsa dashboard, yapmamışsa giriş ekranı.
        // (Şablondan gelen Privacy / Error action'ları kaldırıldı; hatalar ErrorPagesController'da.)
        public IActionResult Index()
        {
            return User.Identity?.IsAuthenticated == true
                ? RedirectToAction("Index", "Dashboard")
                : RedirectToAction("SignIn", "Login");
        }
    }
}
