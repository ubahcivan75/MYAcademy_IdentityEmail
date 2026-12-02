namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Aktif kullanıcının klasör sayıları (sidebar, profil ve dashboard ortak kullanır).</summary>
    public class MailCounts
    {
        public int Inbox { get; set; }
        public int Unread { get; set; }
        public int Sent { get; set; }
        public int Starred { get; set; }
        public int Drafts { get; set; }
        public int Trash { get; set; }
        public int TodayIncoming { get; set; }

        public int Read => Inbox - Unread;
        public int ReadPercent => Inbox == 0 ? 0 : (int)Math.Round(Read * 100.0 / Inbox);
    }

    /// <summary>Grafikte bir gün: gelen ve giden mesaj sayısı.</summary>
    public class DayTraffic
    {
        public DateTime Date { get; set; }
        public string Label { get; set; } = string.Empty;   // "Pzt 30"
        public int Incoming { get; set; }
        public int Outgoing { get; set; }
    }
}
