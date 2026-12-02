using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Navbar: oturumdaki kullanıcı + bildirim zili (okunmamış mesajlar).</summary>
    public class NavbarViewModel
    {
        public AppUser? User { get; set; }
        public int UnreadCount { get; set; }
        public List<MessageListItemViewModel> LatestUnread { get; set; } = new();
    }
}
