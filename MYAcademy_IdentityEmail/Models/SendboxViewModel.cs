namespace MYAcademy_IdentityEmail.Models
{
    public class SendboxViewModel
    {
        public List<MessageListItemViewModel> Messages { get; set; } = new();

        /// <summary>Kullanıcının gönderdiği TÜM mesaj sayısı (aramadan bağımsız).</summary>
        public int TotalCount { get; set; }

        /// <summary>Alıcının henüz açmadığı mesaj sayısı.</summary>
        public int NotReadByReceiverCount { get; set; }

        public string? Search { get; set; }

        /// <summary>CASE 11 — "Etiketle" menüsündeki etiketler</summary>
        public List<LabelOption> Labels { get; set; } = new();
        public bool IsSearching => !string.IsNullOrWhiteSpace(Search);
    }
}
