using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class ForgotPasswordViewModel
    {
        [Display(Name = "E-posta")]
        [Required(ErrorMessage = "E-posta adresini gir.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi gir.")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        // Linkten gelir, formda gizli alan olarak taşınır
        [Required] public string UserId { get; set; } = string.Empty;
        [Required] public string Token { get; set; } = string.Empty;

        [Display(Name = "Yeni Şifre")]
        [Required(ErrorMessage = "Yeni şifreni gir.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Şifre en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Display(Name = "Yeni Şifre Tekrar")]
        [Required(ErrorMessage = "Yeni şifreni tekrar gir.")]
        [Compare(nameof(NewPassword), ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
