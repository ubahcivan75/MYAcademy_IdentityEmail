using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmail.Controllers
{
    // Tasarım aşamasında layout'u denemek için kullanılan sayfaydı.
    // Artık kullanılmıyor; eski bağlantılar dashboard'a yönlenir.
    public class MessageLayoutController : Controller
    {
        public IActionResult Index() => RedirectToAction("Index", "Dashboard");
    }
}
