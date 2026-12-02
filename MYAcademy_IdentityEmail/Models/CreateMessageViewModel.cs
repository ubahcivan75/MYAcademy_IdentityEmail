using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>
    /// Yeni mesaj formu. Entity (Message) yerine ViewModel kullanılır; böylece
    /// SenderEmail, SendDate, IsRead gibi alanlar formdan DIŞARIDAN gönderilemez (over-posting koruması).
    /// </summary>
    public class CreateMessageViewModel
    {
        [Display(Name = "Kime")]
        [Required(ErrorMessage = "Alıcının e-posta adresini giriniz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(100, ErrorMessage = "E-posta en fazla 100 karakter olabilir.")]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Display(Name = "Konu")]
        [Required(ErrorMessage = "Konu boş bırakılamaz.")]
        [StringLength(150, ErrorMessage = "Konu en fazla 150 karakter olabilir.")]
        public string Subject { get; set; } = string.Empty;

        [Display(Name = "Mesaj")]
        [Required(ErrorMessage = "Mesaj içeriği boş bırakılamaz.")]
        [StringLength(5000, ErrorMessage = "Mesaj en fazla 5000 karakter olabilir.")]
        public string MessageDetail { get; set; } = string.Empty;

        [Display(Name = "Etiket")]
        [Required(ErrorMessage = "Bir etiket seçiniz.")]
        public int? CategoryId { get; set; }

        // ---- CASE 07: Yanıtla / İlet ----
        // Form içinde gizli alan olarak taşınır; hata olursa ekran aynı modda geri gelir.
        public ComposeMode Mode { get; set; } = ComposeMode.New;
        public int? SourceMessageId { get; set; }

        // ---- CASE 08: Düzenlenen taslağın Id'si (yeni mesajda null) ----
        public int? DraftId { get; set; }

        [BindNever, ValidateNever]
        public string? SourceSubject { get; set; }

        [BindNever, ValidateNever]
        public string? SourcePerson { get; set; }

        // ---- Sadece ekranda gösterim için (formdan bağlanmaz, doğrulanmaz) ----
        [BindNever, ValidateNever]
        public string? SenderDisplay { get; set; }

        [BindNever, ValidateNever]
        public List<SelectListItem> Categories { get; set; } = new();
    }

    public enum ComposeMode { New, Reply, Forward }
}
