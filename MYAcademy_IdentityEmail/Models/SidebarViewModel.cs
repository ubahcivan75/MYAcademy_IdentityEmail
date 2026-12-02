namespace MYAcademy_IdentityEmail.Models
{
    public class SidebarViewModel
    {
        public string ActiveAction { get; set; } = string.Empty;
        public int InboxTotal { get; set; }
        public int InboxUnread { get; set; }
        public int SentCount { get; set; }
        public int DraftCount { get; set; }
        public int StarredCount { get; set; }
        public int TrashCount { get; set; }

        // CASE 11
        public List<LabelOption> Labels { get; set; } = new();
        public int? ActiveLabelId { get; set; }
        public int TodayCount { get; set; }

        public int ReadPercent => InboxTotal == 0 ? 0 : (int)Math.Round((InboxTotal - InboxUnread) * 100.0 / InboxTotal);

        public string Active(params string[] actions) =>
            actions.Any(a => string.Equals(a, ActiveAction, StringComparison.OrdinalIgnoreCase)) ? "active" : "";
    }
}
