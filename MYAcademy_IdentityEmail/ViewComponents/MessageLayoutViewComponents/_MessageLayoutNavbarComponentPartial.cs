using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    // Navbar: kullanıcı bilgisi + bildirim zili. Hepsi veritabanından, aktif kullanıcıya özel.
    public class _MessageLayoutNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly EmailContext _context;

        public _MessageLayoutNavbarComponentPartial(UserManager<AppUser> userManager, EmailContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            var model = new NavbarViewModel { User = user };

            if (user?.Email != null)
            {
                var email = user.Email;
                var unread = _context.Messages.AsNoTracking()
                    .Where(m => m.ReceiverEmail == email && !m.IsDraft && m.ReceiverDeletedAt == null && !m.IsRead);

                model.UnreadCount = await unread.CountAsync();

                // CASE 16 — Bildirim zili: son 5 okunmamış mesaj (statik değil)
                model.LatestUnread = await (
                    from m in unread
                    let s = _context.Users.Where(u => u.Email == m.SenderEmail).OrderBy(u => u.Id).FirstOrDefault()
                    orderby m.SendDate descending
                    select new MessageListItemViewModel
                    {
                        MessageId = m.MessageId,
                        ContactEmail = m.SenderEmail,
                        ContactName = s != null ? s.Name : null,
                        ContactSurname = s != null ? s.Surname : null,
                        ContactImageUrl = s != null ? s.ImageUrl : null,
                        Subject = m.Subject,
                        SendDate = m.SendDate,
                        IsRead = false
                    })
                    .Take(5)
                    .ToListAsync();
            }

            return View(model);
        }
    }
}
