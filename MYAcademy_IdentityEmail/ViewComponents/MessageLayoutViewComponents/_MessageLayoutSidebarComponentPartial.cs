using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Helpers;
using MYAcademy_IdentityEmail.Models;
using MYAcademy_IdentityEmail.Services;

namespace MYAcademy_IdentityEmail.ViewComponents.MessageLayoutViewComponents
{
    // Sidebar sayaçları her sayfada veritabanından, aktif kullanıcıya özel hesaplanır
    public class _MessageLayoutSidebarComponentPartial : ViewComponent
    {
        private readonly IMailStatsService _stats;
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutSidebarComponentPartial(IMailStatsService stats, UserManager<AppUser> userManager)
        {
            _stats = stats;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new SidebarViewModel
            {
                ActiveAction = ViewContext.RouteData.Values["action"]?.ToString() ?? "",
                ActiveLabelId = ViewContext.RouteData.Values["action"]?.ToString() == "Label"
                    && int.TryParse(ViewContext.RouteData.Values["id"]?.ToString(), out var lid) ? lid : null
            };

            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user?.Email != null)
            {
                // CASE 14 — Sayılar tek yerden (IMailStatsService): dashboard ve profil ile birebir aynı
                var c = await _stats.GetCountsAsync(user.Email);
                model.InboxTotal = c.Inbox;
                model.InboxUnread = c.Unread;
                model.SentCount = c.Sent;
                model.DraftCount = c.Drafts;
                model.StarredCount = c.Starred;
                model.TrashCount = c.Trash;
                model.TodayCount = c.TodayIncoming;
                model.Labels = await _stats.GetLabelStatsAsync(user.Email);
            }

            return View(model);
        }
    }
}
