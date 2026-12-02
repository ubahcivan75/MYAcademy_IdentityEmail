using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmail.Models
{
    public class ConfirmMailViewModel
    {
        [Display(Name = "E-posta")]
        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Doğrulama Kodu")]
        [Required(ErrorMessage = "Doğrulama kodunu giriniz.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "Kod 6 haneli bir sayı olmalıdır.")]
        public string Code { get; set; } = string.Empty;
    }
}
