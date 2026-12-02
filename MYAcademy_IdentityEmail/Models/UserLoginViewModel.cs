using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class UserLoginViewModel
    {
        [Display(Name = "Kullanıcı Adı veya E-posta")]
        [Required(ErrorMessage = "Kullanıcı adı veya e-posta zorunludur.")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "Şifre")]
        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Beni hatırla")]
        public bool RememberMe { get; set; }

        // Giriş öncesi gitmek istediği sayfa (ör. /Message/Sendbox)
        public string? ReturnUrl { get; set; }
    }
}
