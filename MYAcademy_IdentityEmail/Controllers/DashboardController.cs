using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.Controllers
{
    // =========================================================================
    // CASE 14 — Dashboard ve istatistikler
    // =========================================================================
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IMailStatsService _stats;
        private readonly EmailContext _context;

        public DashboardController(UserManager<AppUser> userManager, IMailStatsService stats, EmailContext context)
        {
            _userManager = userManager;
            _stats = stats;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            // Son gelen 5 mesaj (gönderenin adıyla)
            var recent = await (
                from m in _context.Messages
                where m.ReceiverEmail == email && !m.IsDraft && m.ReceiverDeletedAt == null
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
                    IsRead = m.IsRead,
                    IsStarred = m.IsStarredByReceiver,
                    CategoryName = m.ReceiverCategory != null ? m.ReceiverCategory.CategoryName : m.Category.CategoryName
                })
                .Take(5)
                .AsNoTracking()
                .ToListAsync();

            return View(new DashboardViewModel
            {
                FirstName = user.Name,
                Counts = await _stats.GetCountsAsync(email),
                Traffic = await _stats.GetDailyTrafficAsync(email, 7),
                Labels = await _stats.GetLabelStatsAsync(email),
                RecentMessages = recent
            });
        }
    }
}
