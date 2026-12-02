using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Helpers;
using MYAcademy_IdentityEmail.Models;

namespace MYAcademy_IdentityEmail.Services
{
    public interface IMailStatsService
    {
        Task<MailCounts> GetCountsAsync(string email);
        Task<List<LabelOption>> GetLabelStatsAsync(string email);
        Task<List<DayTraffic>> GetDailyTrafficAsync(string email, int days = 7);
    }

    /// <summary>
    /// CASE 14 — Tüm istatistikler tek yerde, AKTİF KULLANICIYA ÖZEL ve veritabanından dinamik.
    /// Kurallar diğer case'lerle aynı: taslak (Case 08), çöp kutusu (Case 10),
    /// kişiye özel yıldız (Case 09) ve kişiye özel etiket (Case 11).
    /// </summary>
    public class MailStatsService : IMailStatsService
    {
        private readonly EmailContext _context;

        public MailStatsService(EmailContext context)
        {
            _context = context;
        }

        public async Task<MailCounts> GetCountsAsync(string email)
        {
            var m = _context.Messages.AsNoTracking();
            var today = DateTime.Today;

            return new MailCounts
            {
                Inbox = await m.CountAsync(x => x.ReceiverEmail == email && !x.IsDraft && x.ReceiverDeletedAt == null),
                Unread = await m.CountAsync(x => x.ReceiverEmail == email && !x.IsDraft && x.ReceiverDeletedAt == null && !x.IsRead),
                Sent = await m.CountAsync(x => x.SenderEmail == email && !x.IsDraft && x.SenderDeletedAt == null),
                Drafts = await m.CountAsync(x => x.SenderEmail == email && x.IsDraft),
                Starred = await m.CountAsync(x => !x.IsDraft &&
                    ((x.ReceiverEmail == email && x.IsStarredByReceiver && x.ReceiverDeletedAt == null) ||
                     (x.SenderEmail == email && x.ReceiverEmail != email && x.IsStarredBySender && x.SenderDeletedAt == null))),
                Trash = await m.CountAsync(x => !x.IsDraft &&
                    ((x.ReceiverEmail == email && x.ReceiverDeletedAt != null && !x.IsPurgedByReceiver) ||
                     (x.SenderEmail == email && x.ReceiverEmail != email && x.SenderDeletedAt != null && !x.IsPurgedBySender))),
                TodayIncoming = await m.CountAsync(x => x.ReceiverEmail == email && !x.IsDraft && x.ReceiverDeletedAt == null && x.SendDate >= today)
            };
        }

        // Her etikette (benim etiketime göre) kaç mesajım var
        public async Task<List<LabelOption>> GetLabelStatsAsync(string email)
        {
            var counts = await _context.Messages.AsNoTracking()
                .Where(x => !x.IsDraft &&
                            ((x.ReceiverEmail == email && x.ReceiverDeletedAt == null) ||
                             (x.SenderEmail == email && x.ReceiverEmail != email && x.SenderDeletedAt == null)))
                .Select(x => x.ReceiverEmail == email ? (x.ReceiverCategoryId ?? x.CategoryId) : x.CategoryId)
                .GroupBy(id => id)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Id, x => x.Count);

            return (await _context.Categories.AsNoTracking().ToListAsync())
                .Select(c => new LabelOption { Id = c.CategoryID, Name = c.CategoryName, Count = counts.GetValueOrDefault(c.CategoryID) })
                .OrderBy(l => MailDisplayHelper.LabelOrder(l.Name)).ThenBy(l => l.Name)
                .ToList();
        }

        // Son N günün gelen / giden mesaj trafiği (bugün dahil). Kalıcı silinenler sayılmaz.
        public async Task<List<DayTraffic>> GetDailyTrafficAsync(string email, int days = 7)
        {
            var start = DateTime.Today.AddDays(-(days - 1));

            var incoming = await _context.Messages.AsNoTracking()
                .Where(x => x.ReceiverEmail == email && !x.IsDraft && !x.IsPurgedByReceiver && x.SendDate >= start)
                .GroupBy(x => x.SendDate.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Day, x => x.Count);

            var outgoing = await _context.Messages.AsNoTracking()
                .Where(x => x.SenderEmail == email && !x.IsDraft && !x.IsPurgedBySender && x.SendDate >= start)
                .GroupBy(x => x.SendDate.Date)
                .Select(g => new { Day = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Day, x => x.Count);

            // Mesaj olmayan günler de 0 ile listede olsun (grafikte boşluk kalmasın)
            return Enumerable.Range(0, days)
                .Select(i => start.AddDays(i))
                .Select(d => new DayTraffic
                {
                    Date = d,
                    Label = d == DateTime.Today ? "Bugün" : d.ToString("ddd d", MailDisplayHelper.Tr),
                    Incoming = incoming.GetValueOrDefault(d),
                    Outgoing = outgoing.GetValueOrDefault(d)
                })
                .ToList();
        }
    }
}
