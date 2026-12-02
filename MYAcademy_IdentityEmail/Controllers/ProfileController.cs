using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    // =========================================================================
    // CASE 12 — Profil yönetimi
    // =========================================================================
    [Authorize]
    public class ProfileController : Controller
    {
        private const long MaxPhotoBytes = 2 * 1024 * 1024;                  // 2 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const string AvatarFolder = "uploads/avatars";

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IMailStatsService _stats;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ProfileController> _logger;

        public ProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
                                 IMailStatsService stats, IWebHostEnvironment env, ILogger<ProfileController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _stats = stats;
            _env = env;
            _logger = logger;
        }

        // Profil bilgilerini görüntüleme
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var page = await BuildPageAsync(user);
            page.Profile = new ProfileEditViewModel
            {
                Name = user.Name,
                Surname = user.Surname,
                UserName = user.UserName ?? string.Empty,
                Description = user.Description
            };
            return View(page);
        }

        // Profil bilgilerini + fotoğrafı güncelleme
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(3 * 1024 * 1024)]   // Fotoğraf + form alanları için üst sınır
        public async Task<IActionResult> Index([Bind(Prefix = "Profile")] ProfileEditViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            // 1) Fotoğraf kontrolü (uzantı + boyut + dosyanın GERÇEK içeriği)
            if (model.Photo is { Length: > 0 })
            {
                var photoError = await ValidatePhotoAsync(model.Photo);
                if (photoError != null)
                    ModelState.AddModelError("Profile.Photo", photoError);
            }

            if (!ModelState.IsValid)
                return await ProfileError(user, model);

            // 2) Kullanıcı adı değiştiyse Identity üzerinden (benzersizlik kontrolüyle) değiştir
            var newUserName = model.UserName.Trim();
            if (!string.Equals(user.UserName, newUserName, StringComparison.Ordinal))
            {
                var result = await _userManager.SetUserNameAsync(user, newUserName);
                if (!result.Succeeded)
                {
                    foreach (var e in result.Errors)
                        ModelState.AddModelError("Profile.UserName", e.Description);
                    return await ProfileError(user, model);
                }
            }

            // 3) Fotoğrafı kaydet (eskisini sil)
            if (model.Photo is { Length: > 0 })
            {
                var oldUrl = user.ImageUrl;
                user.ImageUrl = await SavePhotoAsync(model.Photo, user.Id);
                DeleteLocalPhoto(oldUrl);
            }

            user.Name = model.Name.Trim();
            user.Surname = model.Surname.Trim();
            user.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

            var update = await _userManager.UpdateAsync(user);
            if (!update.Succeeded)
            {
                foreach (var e in update.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return await ProfileError(user, model);
            }

            // Oturum çerezindeki bilgiler (kullanıcı adı vb.) yenilensin
            await _signInManager.RefreshSignInAsync(user);

            TempData["MailToast"] = "Profilin güncellendi ✨";
            return RedirectToAction(nameof(Index));
        }

        // Profil fotoğrafını kaldır
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePhoto()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (!string.IsNullOrEmpty(user.ImageUrl))
            {
                DeleteLocalPhoto(user.ImageUrl);
                user.ImageUrl = null;
                await _userManager.UpdateAsync(user);
                TempData["MailToast"] = "Profil fotoğrafın kaldırıldı.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Şifre değiştirme
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (ModelState.IsValid)
            {
                if (model.CurrentPassword == model.NewPassword)
                {
                    ModelState.AddModelError("Password.NewPassword", "Yeni şifre mevcut şifrenle aynı olamaz.");
                }
                else
                {
                    // Identity: mevcut şifreyi doğrular + şifre politikasını (Case 01) uygular
                    var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
                    if (result.Succeeded)
                    {
                        // Güvenlik damgası değişti → bu oturumu yenile, diğer cihazlardaki oturumlar düşer
                        await _signInManager.RefreshSignInAsync(user);
                        _logger.LogInformation("Kullanıcı şifresini değiştirdi: {User}", user.UserName);

                        TempData["MailToast"] = "Şifren başarıyla değiştirildi 🔒";
                        return RedirectToAction(nameof(Index));
                    }

                    foreach (var e in result.Errors)
                    {
                        var key = e.Code == "PasswordMismatch" ? "Password.CurrentPassword" : "Password.NewPassword";
                        ModelState.AddModelError(key, e.Code == "PasswordMismatch" ? "Mevcut şifren hatalı." : e.Description);
                    }
                }
            }

            var page = await BuildPageAsync(user);
            page.Profile = new ProfileEditViewModel
            {
                Name = user.Name, Surname = user.Surname, UserName = user.UserName ?? "", Description = user.Description
            };
            ViewData["OpenSection"] = "security";
            return View(nameof(Index), page);   // Şifre alanları güvenlik için geri doldurulmaz
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------
        private async Task<IActionResult> ProfileError(AppUser user, ProfileEditViewModel model)
        {
            var page = await BuildPageAsync(user);
            model.Photo = null;
            page.Profile = model;
            return View(nameof(Index), page);
        }

        private async Task<ProfilePageViewModel> BuildPageAsync(AppUser user)
        {
            var c = await _stats.GetCountsAsync(user.Email!);   // CASE 14: ortak istatistik servisi
            return new ProfilePageViewModel
            {
                Email = user.Email!,
                EmailConfirmed = user.EmailConfirmed,
                ImageUrl = user.ImageUrl,
                InboxCount = c.Inbox,
                SentCount = c.Sent,
                DraftCount = c.Drafts,
                StarredCount = c.Starred
            };
        }

        // Uzantıya güvenmeyiz: dosyanın ilk baytlarına (imzasına) bakarız
        private static async Task<string?> ValidatePhotoAsync(IFormFile file)
        {
            if (file.Length > MaxPhotoBytes)
                return "Fotoğraf en fazla 2 MB olabilir.";

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext))
                return "Sadece JPG, PNG veya WEBP yükleyebilirsin.";

            var header = new byte[12];
            await using (var s = file.OpenReadStream())
            {
                int read = await s.ReadAsync(header);
                if (read < 12) return "Dosya geçerli bir resim değil.";
            }

            bool isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            bool isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
            bool isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                       && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

            return isJpeg || isPng || isWebp ? null : "Dosya geçerli bir resim değil.";
        }

        // Dosya adını kullanıcı belirlemez → rastgele isim (path traversal / üzerine yazma olmaz)
        private async Task<string> SavePhotoAsync(IFormFile file, string userId)
        {
            var folder = Path.Combine(_env.WebRootPath, AvatarFolder.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(folder);

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext == ".jpeg") ext = ".jpg";
            var fileName = $"{userId}_{Guid.NewGuid():N}{ext}";

            await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew);
            await file.CopyToAsync(stream);

            return $"/{AvatarFolder}/{fileName}";
        }

        // Sadece bizim klasörümüzdeki dosyalar silinir
        private void DeleteLocalPhoto(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith($"/{AvatarFolder}/", StringComparison.OrdinalIgnoreCase))
                return;

            var fileName = Path.GetFileName(url);
            var path = Path.Combine(_env.WebRootPath, AvatarFolder.Replace('/', Path.DirectorySeparatorChar), fileName);
            try
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(ex, "Eski profil fotoğrafı silinemedi: {Path}", path);
            }
        }
    }
}
