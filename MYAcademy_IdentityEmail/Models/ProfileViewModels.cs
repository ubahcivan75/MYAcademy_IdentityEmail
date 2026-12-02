using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Profil sayfasının tamamı: üstteki kart + iki form (profil, şifre).</summary>
    public class ProfilePageViewModel
    {
        // ---- Sadece gösterim ----
        public string Email { get; set; } = string.Empty;
        public bool EmailConfirmed { get; set; }
        public string? ImageUrl { get; set; }
        public int InboxCount { get; set; }
        public int SentCount { get; set; }
        public int StarredCount { get; set; }
        public int DraftCount { get; set; }

        // ---- Formlar (input adları "Profile.Name", "Password.NewPassword" ... olur) ----
        public ProfileEditViewModel Profile { get; set; } = new();
        public ChangePasswordViewModel Password { get; set; } = new();
    }

    public class ProfileEditViewModel
    {
        [Display(Name = "Ad")]
        [Required(ErrorMessage = "Ad alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2–50 karakter arasında olmalıdır.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Soyad")]
        [Required(ErrorMessage = "Soyad alanı zorunludur.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyad 2–50 karakter arasında olmalıdır.")]
        public string Surname { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı Adı")]
        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        [StringLength(30, MinimumLength = 3, ErrorMessage = "Kullanıcı adı 3–30 karakter arasında olmalıdır.")]
        [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Kullanıcı adında yalnızca İngilizce harf, rakam, nokta, alt çizgi ve tire kullanılabilir.")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "Hakkımda")]
        [StringLength(300, ErrorMessage = "Hakkımda en fazla 300 karakter olabilir.")]
        public string? Description { get; set; }

        [Display(Name = "Profil Fotoğrafı")]
        public IFormFile? Photo { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Display(Name = "Mevcut Şifre")]
        [Required(ErrorMessage = "Mevcut şifreni gir.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;

        [Display(Name = "Yeni Şifre")]
        [Required(ErrorMessage = "Yeni şifreni gir.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Display(Name = "Yeni Şifre Tekrar")]
        [Required(ErrorMessage = "Yeni şifreni tekrar gir.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Yeni şifreler birbiriyle eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
