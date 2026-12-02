namespace MYAcademy_IdentityEmail.Models
{
    public class DashboardViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public MailCounts Counts { get; set; } = new();
        public List<DayTraffic> Traffic { get; set; } = new();
        public List<LabelOption> Labels { get; set; } = new();
        public List<MessageListItemViewModel> RecentMessages { get; set; } = new();

        public int WeekIncoming => Traffic.Sum(t => t.Incoming);
        public int WeekOutgoing => Traffic.Sum(t => t.Outgoing);
        public DayTraffic? BusiestDay => Traffic.Where(t => t.Incoming + t.Outgoing > 0)
                                                .OrderByDescending(t => t.Incoming + t.Outgoing).FirstOrDefault();
    }
}
