namespace MYAcademy_IdentityEmail.Models
{
    public class MessageDetailViewModel
    {
        public int MessageId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string MessageDetail { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public string? CategoryName { get; set; }

        public string SenderEmail { get; set; } = string.Empty;
        public string SenderFullName { get; set; } = string.Empty;
        public string? SenderImageUrl { get; set; }

        public string ReceiverEmail { get; set; } = string.Empty;
        public string ReceiverFullName { get; set; } = string.Empty;

        /// <summary>Mesajı görüntüleyen kullanıcı alıcı mı? (false ise gönderendir)</summary>
        public bool IsIncoming { get; set; }

        // CASE 09 — Görüntüleyen kullanıcı bu mesajı yıldızladı mı?
        public bool IsStarred { get; set; }

        // CASE 10 — Görüntüleyen kullanıcının çöp kutusunda mı?
        public bool IsInTrash { get; set; }

        // CASE 11 — Görüntüleyen kullanıcının bu mesaja verdiği etiket + seçenekler
        public int? CategoryId { get; set; }
        public List<LabelOption> Labels { get; set; } = new();
    }
}
