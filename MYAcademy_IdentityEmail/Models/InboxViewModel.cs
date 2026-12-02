namespace MYAcademy_IdentityEmail.Models
{
    public class InboxViewModel
    {
        public List<MessageListItemViewModel> Messages { get; set; } = new();

        /// <summary>Kullanıcının gelen kutusundaki TÜM mesaj sayısı (aramadan bağımsız).</summary>
        public int TotalCount { get; set; }

        /// <summary>Okunmamış mesaj sayısı (aramadan bağımsız).</summary>
        public int UnreadCount { get; set; }

        /// <summary>Arama terimi (boşsa arama yapılmamıştır).</summary>
        public string? Search { get; set; }

        /// <summary>CASE 11 — "Etiketle" menüsündeki etiketler</summary>
        public List<LabelOption> Labels { get; set; } = new();

        public bool IsSearching => !string.IsNullOrWhiteSpace(Search);
    }
}
