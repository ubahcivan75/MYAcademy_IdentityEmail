using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Helpers;
using MYAcademy_IdentityEmail.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmail.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private const int PreviewLength = 140;

        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public MessageController(EmailContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // =====================================================================
        // CASE 04 — Gelen Kutusu
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Inbox(string? search)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var email = user.Email!;
            search = search?.Trim();

            // Gönderenin ad-soyadı: her mesaj için EN FAZLA BİR kullanıcı alınır.
            // (Klasik JOIN, aynı e-postayla birden fazla kullanıcı varsa mesajı çoğaltır.)
            var query =
                from m in _context.Messages
                where m.ReceiverEmail == email && !m.IsDraft          // Taslaklar alıcıya görünmez
                      && m.ReceiverDeletedAt == null                   // Çöp kutusundakiler görünmez
                let s = _context.Users.Where(u => u.Email == m.SenderEmail).OrderBy(u => u.Id).FirstOrDefault()
                select new { Message = m, Sender = s };

            // Gönderen (ad, soyad, e-posta), konu ve içerikte arama — SQL tarafında çalışır
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(x =>
                    x.Message.Subject.Contains(search) ||
                    x.Message.MessageDetail.Contains(search) ||
                    x.Message.SenderEmail.Contains(search) ||
                    (x.Sender != null && (x.Sender.Name.Contains(search) ||
                                          x.Sender.Surname.Contains(search) ||
                                          (x.Sender.Name + " " + x.Sender.Surname).Contains(search))));
            }

            var messages = await query
                .OrderByDescending(x => x.Message.SendDate)          // Yeniden eskiye
                .Select(x => new MessageListItemViewModel
                {
                    MessageId = x.Message.MessageId,
                    ContactEmail = x.Message.SenderEmail,
                    ContactName = x.Sender != null ? x.Sender.Name : null,
                    ContactSurname = x.Sender != null ? x.Sender.Surname : null,
                    ContactImageUrl = x.Sender != null ? x.Sender.ImageUrl : null,
                    Subject = x.Message.Subject,
                    Preview = x.Message.MessageDetail.Length > PreviewLength
                        ? x.Message.MessageDetail.Substring(0, PreviewLength) + "…"
                        : x.Message.MessageDetail,
                    SendDate = x.Message.SendDate,
                    IsRead = x.Message.IsRead,
                    CategoryName = (x.Message.ReceiverCategory != null ? x.Message.ReceiverCategory.CategoryName : x.Message.Category.CategoryName),   // Alıcı olarak BENİM etiketim
                    IsStarred = x.Message.IsStarredByReceiver,       // Alıcı olarak benim yıldızım
                    IsIncoming = true
                })
                .AsNoTracking()
                .ToListAsync();

            // Sayaçlar aramadan bağımsız, her zaman veritabanından dinamik
            var model = new InboxViewModel
            {
                Messages = messages,
                Search = search,
                TotalCount = await _context.Messages.CountAsync(m => m.ReceiverEmail == email && !m.IsDraft && m.ReceiverDeletedAt == null),
                UnreadCount = await _context.Messages.CountAsync(m => m.ReceiverEmail == email && !m.IsDraft && m.ReceiverDeletedAt == null && !m.IsRead),
                Labels = await GetLabelsAsync()
            };

            return View(model);
        }

        // Seçili mesajları okundu / okunmadı yap (toplu işlem)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsRead(int[] ids, bool isRead, string? search)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (ids.Length > 0)
            {
                // Sadece kullanıcının KENDİ gelen mesajları güncellenir
                var updated = await _context.Messages
                    .Where(m => ids.Contains(m.MessageId) && m.ReceiverEmail == user.Email && !m.IsDraft)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, isRead));

                TempData["MailToast"] = $"{updated} mesaj {(isRead ? "okundu" : "okunmadı")} olarak işaretlendi.";
            }

            return RedirectToAction(nameof(Inbox), new { search });
        }

        // Mesaj detayı — açıldığında okundu işaretlenir (yanıtla / ilet Case 07'de)
        [HttpGet]
        public async Task<IActionResult> MessageDetail(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var message = await _context.Messages
                .Include(m => m.Category)
                .Include(m => m.ReceiverCategory)
                .FirstOrDefaultAsync(m => m.MessageId == id &&
                                          ((m.ReceiverEmail == user.Email && !m.IsDraft && !m.IsPurgedByReceiver) ||
                                           (m.SenderEmail == user.Email && !m.IsPurgedBySender)));

            // Başkasının mesajı ya da olmayan mesaj → 404 (varlığını bile ele vermeyiz)
            if (message == null) return NotFound();

            // Kendi taslağımızsa detay yerine düzenleme ekranını aç
            if (message.IsDraft)
                return RedirectToAction(nameof(CreateMessage), new { draft = message.MessageId });

            bool isIncoming = message.ReceiverEmail == user.Email;
            if (isIncoming && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var people = await _context.Users
                .Where(u => u.Email == message.SenderEmail || u.Email == message.ReceiverEmail)
                .Select(u => new { u.Email, u.Name, u.Surname, u.ImageUrl })
                .AsNoTracking()
                .ToListAsync();

            var sender = people.FirstOrDefault(p => p.Email == message.SenderEmail);
            var receiver = people.FirstOrDefault(p => p.Email == message.ReceiverEmail);

            return View(new MessageDetailViewModel
            {
                MessageId = message.MessageId,
                Subject = message.Subject,
                MessageDetail = message.MessageDetail,
                SendDate = message.SendDate,
                IsRead = message.IsRead,
                // Etiket kişiye özel: alıcıysam kendi etiketim, göndericiysem yazarken seçtiğim
                CategoryName = isIncoming ? (message.ReceiverCategory ?? message.Category)?.CategoryName : message.Category?.CategoryName,
                CategoryId = isIncoming ? (message.ReceiverCategoryId ?? message.CategoryId) : message.CategoryId,
                Labels = await GetLabelsAsync(),
                SenderEmail = message.SenderEmail,
                SenderFullName = sender != null ? $"{sender.Name} {sender.Surname}" : message.SenderEmail,
                SenderImageUrl = sender?.ImageUrl,
                ReceiverEmail = message.ReceiverEmail,
                ReceiverFullName = receiver != null ? $"{receiver.Name} {receiver.Surname}" : message.ReceiverEmail,
                IsIncoming = isIncoming,
                IsStarred = isIncoming ? message.IsStarredByReceiver : message.IsStarredBySender,
                IsInTrash = isIncoming ? message.ReceiverDeletedAt != null : message.SenderDeletedAt != null
            });
        }

        // =====================================================================
        // CASE 05 — Gönderilenler
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Sendbox(string? search)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var email = user.Email!;
            search = search?.Trim();

            // Alıcının ad-soyadı: her mesaj için EN FAZLA BİR kullanıcı (çoğalmayı önler)
            var query =
                from m in _context.Messages
                where m.SenderEmail == email && !m.IsDraft && m.SenderDeletedAt == null
                let r = _context.Users.Where(u => u.Email == m.ReceiverEmail).OrderBy(u => u.Id).FirstOrDefault()
                select new { Message = m, Receiver = r };

            // Alıcı (ad, soyad, e-posta), konu ve içerikte arama
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(x =>
                    x.Message.Subject.Contains(search) ||
                    x.Message.MessageDetail.Contains(search) ||
                    x.Message.ReceiverEmail.Contains(search) ||
                    (x.Receiver != null && (x.Receiver.Name.Contains(search) ||
                                            x.Receiver.Surname.Contains(search) ||
                                            (x.Receiver.Name + " " + x.Receiver.Surname).Contains(search))));
            }

            var messages = await query
                .OrderByDescending(x => x.Message.SendDate)
                .Select(x => new MessageListItemViewModel
                {
                    MessageId = x.Message.MessageId,
                    ContactEmail = x.Message.ReceiverEmail,
                    ContactName = x.Receiver != null ? x.Receiver.Name : null,
                    ContactSurname = x.Receiver != null ? x.Receiver.Surname : null,
                    ContactImageUrl = x.Receiver != null ? x.Receiver.ImageUrl : null,
                    Subject = x.Message.Subject,
                    Preview = x.Message.MessageDetail.Length > PreviewLength
                        ? x.Message.MessageDetail.Substring(0, PreviewLength) + "…"
                        : x.Message.MessageDetail,
                    SendDate = x.Message.SendDate,
                    IsRead = x.Message.IsRead,          // Burada: alıcı okudu mu?
                    CategoryName = x.Message.ReceiverEmail == email ? (x.Message.ReceiverCategory != null ? x.Message.ReceiverCategory.CategoryName : x.Message.Category.CategoryName) : x.Message.Category.CategoryName,
                    // Gönderen olarak benim yıldızım (kendime gönderdiysem alıcı yıldızı geçerli)
                    IsStarred = x.Message.ReceiverEmail == email ? x.Message.IsStarredByReceiver : x.Message.IsStarredBySender,
                    IsIncoming = false
                })
                .AsNoTracking()
                .ToListAsync();

            var model = new SendboxViewModel
            {
                Messages = messages,
                Search = search,
                TotalCount = await _context.Messages.CountAsync(m => m.SenderEmail == email && !m.IsDraft && m.SenderDeletedAt == null),
                NotReadByReceiverCount = await _context.Messages.CountAsync(m => m.SenderEmail == email && !m.IsDraft && m.SenderDeletedAt == null && !m.IsRead),
                Labels = await GetLabelsAsync()
            };

            return View(model);
        }

        // =====================================================================
        // CASE 06 — Yeni mesaj oluşturma (sistem içi)
        // =====================================================================
        // ?to=mail       → alıcısı dolu yeni mesaj
        // ?replyTo=5     → 5 numaralı mesajı YANITLA  (Case 07)
        // ?forward=5     → 5 numaralı mesajı İLET     (Case 07)
        // ?draft=5       → 5 numaralı TASLAĞI düzenle (Case 08)
        [HttpGet]
        public async Task<IActionResult> CreateMessage(string? to, int? replyTo, int? forward, int? draft)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var model = new CreateMessageViewModel { ReceiverEmail = to ?? string.Empty };

            if (draft.HasValue)
            {
                var d = await FindOwnDraftAsync(draft.Value, user.Email!);
                if (d == null) return NotFound();

                model.DraftId = d.MessageId;
                model.ReceiverEmail = d.ReceiverEmail;
                model.Subject = d.Subject;
                model.MessageDetail = d.MessageDetail;
                model.CategoryId = d.CategoryId;
            }

            int? sourceId = replyTo ?? forward;
            if (sourceId.HasValue)
            {
                // Yalnızca kullanıcının kendi (gelen/giden) mesajı yanıtlanabilir/iletilebilir
                var source = await FindOwnMessageAsync(sourceId.Value, user.Email!);
                if (source == null) return NotFound();

                var names = await GetFullNamesAsync(source.SenderEmail, source.ReceiverEmail);
                string senderName = names.GetValueOrDefault(source.SenderEmail, source.SenderEmail);
                string receiverName = names.GetValueOrDefault(source.ReceiverEmail, source.ReceiverEmail);
                string date = MailDisplayHelper.FullDate(source.SendDate);

                model.SourceMessageId = source.MessageId;
                model.CategoryId = source.ReceiverEmail == user.Email ? (source.ReceiverCategoryId ?? source.CategoryId) : source.CategoryId;

                if (replyTo.HasValue)
                {
                    model.Mode = ComposeMode.Reply;
                    // Gelen mesajsa gönderene, kendi gönderdiğimiz mesajsa yine alıcıya yanıt
                    model.ReceiverEmail = source.ReceiverEmail == user.Email ? source.SenderEmail : source.ReceiverEmail;
                    model.Subject = WithPrefix("Ynt: ", source.Subject);

                    string header = $"\n\n---- {date} tarihinde {senderName} <{source.SenderEmail}> yazdı: ----\n";
                    string quoted = string.Join("\n", source.MessageDetail.Split('\n').Select(l => "> " + l.TrimEnd('\r')));
                    model.MessageDetail = FitBody(header, quoted);
                }
                else
                {
                    model.Mode = ComposeMode.Forward;
                    model.ReceiverEmail = string.Empty;   // İletilecek kişiyi kullanıcı seçer
                    model.Subject = WithPrefix("İlt: ", source.Subject);

                    string header =
                        "\n\n---------- İletilen mesaj ----------\n" +
                        $"Kimden: {senderName} <{source.SenderEmail}>\n" +
                        $"Tarih: {date}\n" +
                        $"Konu: {source.Subject}\n" +
                        $"Kime: {receiverName} <{source.ReceiverEmail}>\n\n";
                    model.MessageDetail = FitBody(header, source.MessageDetail);
                }
            }

            await FillComposeAsync(model, user);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMessage(CreateMessageViewModel model, string? submitAction)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            model.ReceiverEmail = model.ReceiverEmail?.Trim() ?? string.Empty;
            model.Subject = model.Subject?.Trim() ?? string.Empty;
            model.MessageDetail ??= string.Empty;

            // CASE 08 — "Taslak olarak kaydet" butonu
            if (submitAction == "draft")
                return await SaveDraftAsync(model, user);

            // 1) Alıcı sistemde kayıtlı mı? (mesajlar yalnızca sistem içi gönderilir)
            var receiver = await _context.Users
                .Where(u => u.Email == model.ReceiverEmail)
                .OrderBy(u => u.Id)
                .Select(u => new { u.Email, u.Name, u.Surname })
                .FirstOrDefaultAsync();

            if (ModelState.IsValid && receiver == null)
                ModelState.AddModelError(nameof(model.ReceiverEmail),
                    "Bu e-posta adresiyle kayıtlı bir kullanıcı yok. Mesajlar yalnızca Postane kullanıcılarına gönderilebilir.");

            // 2) Seçilen kategori gerçekten var mı? (formla oynanmasına karşı)
            if (model.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.CategoryID == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Geçersiz etiket seçimi.");

            if (!ModelState.IsValid)
            {
                await FillComposeAsync(model, user);
                return View(model);
            }

            // 3) Taslaktan gönderiliyorsa AYNI kayıt gönderilmiş mesaja dönüşür; değilse yeni kayıt
            Message message;
            if (model.DraftId.HasValue)
            {
                var existing = await _context.Messages
                    .FirstOrDefaultAsync(m => m.MessageId == model.DraftId && m.SenderEmail == user.Email && m.IsDraft);
                if (existing == null) return NotFound();
                message = existing;
            }
            else
            {
                message = new Message();
                _context.Messages.Add(message);
            }

            // Gönderen OTURUMDAN, tarih SUNUCUDAN alınır — formdan asla
            message.SenderEmail = user.Email!;
            message.ReceiverEmail = receiver!.Email!;
            message.Subject = model.Subject;
            message.MessageDetail = model.MessageDetail;
            message.CategoryId = model.CategoryId!.Value;
            message.ReceiverCategoryId = model.CategoryId!.Value;   // Alıcının etiketi başta aynı; sonra alıcı değiştirebilir
            message.SendDate = DateTime.Now;
            message.IsRead = false;
            message.IsDraft = false;

            await _context.SaveChangesAsync();

            // 4) Başarılı gönderim bildirimi (layout'taki toast gösterir)
            string who = $"{receiver.Name} {receiver.Surname}";
            TempData["MailToast"] = model.Mode switch
            {
                ComposeMode.Reply => $"Yanıtın {who} kişisine gönderildi ↩",
                ComposeMode.Forward => $"Mesaj {who} kişisine iletildi ↪",
                _ => $"Mesajın {who} kişisine gönderildi ✉"
            };
            return RedirectToAction(nameof(Sendbox));
        }

        // =====================================================================
        // CASE 09 — Yıldızlı mesajlar
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Starred()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            // Bana gelen VE benim gönderdiğim mesajlar; her biri için "benim" yıldızıma bakılır
            var messages = await (
                from m in _context.Messages
                where !m.IsDraft &&
                      ((m.ReceiverEmail == email && m.IsStarredByReceiver && m.ReceiverDeletedAt == null) ||
                       (m.SenderEmail == email && m.ReceiverEmail != email && m.IsStarredBySender && m.SenderDeletedAt == null))
                let incoming = m.ReceiverEmail == email
                let contactEmail = incoming ? m.SenderEmail : m.ReceiverEmail
                let c = _context.Users.Where(u => u.Email == contactEmail).OrderBy(u => u.Id).FirstOrDefault()
                orderby m.SendDate descending
                select new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    ContactEmail = contactEmail,
                    ContactName = c != null ? c.Name : null,
                    ContactSurname = c != null ? c.Surname : null,
                    ContactImageUrl = c != null ? c.ImageUrl : null,
                    Subject = m.Subject,
                    Preview = m.MessageDetail.Length > PreviewLength
                        ? m.MessageDetail.Substring(0, PreviewLength) + "…"
                        : m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = incoming ? m.IsRead : true,   // Giden mesajda "okunmamış" vurgusu olmasın
                    CategoryName = incoming ? (m.ReceiverCategory != null ? m.ReceiverCategory.CategoryName : m.Category.CategoryName) : m.Category.CategoryName,
                    IsStarred = true,
                    IsIncoming = incoming
                })
                .AsNoTracking()
                .ToListAsync();

            return View(messages);
        }

        // Yıldız ekle / kaldır (AJAX). JSON döner: { starred, count }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStar(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();
            var email = user.Email!;

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.MessageId == id && !m.IsDraft &&
                                          ((m.ReceiverEmail == email && !m.IsPurgedByReceiver) ||
                                           (m.SenderEmail == email && !m.IsPurgedBySender)));
            if (message == null) return NotFound();

            // Alıcıysam alıcı yıldızını, göndericiysem gönderici yıldızını değiştiririm.
            // Böylece karşı tarafın yıldızı ETKİLENMEZ.
            bool starred;
            if (message.ReceiverEmail == email)
                starred = message.IsStarredByReceiver = !message.IsStarredByReceiver;
            else
                starred = message.IsStarredBySender = !message.IsStarredBySender;

            await _context.SaveChangesAsync();

            int count = await StarredCountQuery(email).CountAsync();
            return Json(new { starred, count });
        }

        // Kullanıcının yıldızlı mesajları (sidebar sayacı da aynı mantığı kullanır)
        private IQueryable<Message> StarredCountQuery(string email) =>
            _context.Messages.Where(m => !m.IsDraft &&
                ((m.ReceiverEmail == email && m.IsStarredByReceiver && m.ReceiverDeletedAt == null) ||
                 (m.SenderEmail == email && m.ReceiverEmail != email && m.IsStarredBySender && m.SenderDeletedAt == null)));

        // =====================================================================
        // CASE 10 — Çöp kutusu (Soft Delete)
        // Kural: Her işlem SADECE oturumdaki kullanıcının "tarafını" değiştirir.
        //        Alıcıysam Receiver* alanları, göndericiysem Sender* alanları.
        //        Böylece benim silmem karşı tarafın mesajını ETKİLEMEZ.
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Trash()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            var messages = await (
                from m in _context.Messages
                where !m.IsDraft &&
                      ((m.ReceiverEmail == email && m.ReceiverDeletedAt != null && !m.IsPurgedByReceiver) ||
                       (m.SenderEmail == email && m.ReceiverEmail != email && m.SenderDeletedAt != null && !m.IsPurgedBySender))
                let incoming = m.ReceiverEmail == email
                let deletedAt = incoming ? m.ReceiverDeletedAt : m.SenderDeletedAt
                let contactEmail = incoming ? m.SenderEmail : m.ReceiverEmail
                let c = _context.Users.Where(u => u.Email == contactEmail).OrderBy(u => u.Id).FirstOrDefault()
                orderby deletedAt descending                           // En son silinen en üstte
                select new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    ContactEmail = contactEmail,
                    ContactName = c != null ? c.Name : null,
                    ContactSurname = c != null ? c.Surname : null,
                    ContactImageUrl = c != null ? c.ImageUrl : null,
                    Subject = m.Subject,
                    Preview = m.MessageDetail.Length > PreviewLength
                        ? m.MessageDetail.Substring(0, PreviewLength) + "…"
                        : m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = true,
                    CategoryName = incoming ? (m.ReceiverCategory != null ? m.ReceiverCategory.CategoryName : m.Category.CategoryName) : m.Category.CategoryName,
                    IsIncoming = incoming,
                    DeletedAt = deletedAt
                })
                .AsNoTracking()
                .ToListAsync();

            return View(messages);
        }

        // Seçili mesajları çöp kutusuna taşı (soft delete)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MoveToTrash(int[] ids, string? returnTo, string? search)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;
            var now = DateTime.Now;

            // Hangi mesajlarda bende "silinmemiş" bir taraf var?
            var targetIds = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && !m.IsDraft &&
                            ((m.ReceiverEmail == email && m.ReceiverDeletedAt == null) ||
                             (m.SenderEmail == email && m.SenderDeletedAt == null)))
                .Select(m => m.MessageId)
                .ToListAsync();

            if (targetIds.Count > 0)
            {
                await _context.Messages
                    .Where(m => targetIds.Contains(m.MessageId) && m.ReceiverEmail == email && m.ReceiverDeletedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReceiverDeletedAt, now));

                await _context.Messages
                    .Where(m => targetIds.Contains(m.MessageId) && m.SenderEmail == email && m.SenderDeletedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.SenderDeletedAt, now));

                TempData["MailToast"] = $"{targetIds.Count} mesaj çöp kutusuna taşındı 🗑";
            }

            return RedirectBack(returnTo, search);
        }

        // Çöp kutusundan geri yükle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int[] ids, string? returnTo)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            int a = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && m.ReceiverEmail == email && m.ReceiverDeletedAt != null && !m.IsPurgedByReceiver)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReceiverDeletedAt, (DateTime?)null));

            int b = await _context.Messages
                .Where(m => ids.Contains(m.MessageId) && m.SenderEmail == email && m.SenderDeletedAt != null && !m.IsPurgedBySender)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.SenderDeletedAt, (DateTime?)null));

            if (a + b > 0)
                TempData["MailToast"] = $"{Math.Max(a, b)} mesaj geri yüklendi ↩";

            return RedirectBack(returnTo ?? nameof(Trash), null);
        }

        // Kalıcı sil: SADECE çöp kutusundaki mesajlar için
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePermanently(int[] ids)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            int count = await PurgeAsync(user.Email!, ids);
            if (count > 0)
                TempData["MailToast"] = $"{count} mesaj kalıcı olarak silindi.";

            return RedirectToAction(nameof(Trash));
        }

        // Çöp kutusunu boşalt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EmptyTrash()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            int count = await PurgeAsync(user.Email!, null);
            TempData["MailToast"] = count > 0 ? $"Çöp kutusu boşaltıldı ({count} mesaj)." : "Çöp kutusu zaten boş.";

            return RedirectToAction(nameof(Trash));
        }

        // ids null ise kullanıcının çöp kutusundaki TÜM mesajlar
        private async Task<int> PurgeAsync(string email, int[]? ids)
        {
            var mine = _context.Messages.AsQueryable();
            if (ids != null)
                mine = mine.Where(m => ids.Contains(m.MessageId));

            var targetIds = await mine
                .Where(m => (m.ReceiverEmail == email && m.ReceiverDeletedAt != null && !m.IsPurgedByReceiver) ||
                            (m.SenderEmail == email && m.SenderDeletedAt != null && !m.IsPurgedBySender))
                .Select(m => m.MessageId)
                .ToListAsync();

            if (targetIds.Count == 0) return 0;

            // 1) Benim tarafımı "kalıcı silindi" yap
            await _context.Messages
                .Where(m => targetIds.Contains(m.MessageId) && m.ReceiverEmail == email && m.ReceiverDeletedAt != null)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsPurgedByReceiver, true));

            await _context.Messages
                .Where(m => targetIds.Contains(m.MessageId) && m.SenderEmail == email && m.SenderDeletedAt != null)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsPurgedBySender, true));

            // 2) Artık İKİ taraf da kalıcı sildiyse satırı veritabanından gerçekten sil
            await _context.Messages
                .Where(m => targetIds.Contains(m.MessageId) && m.IsPurgedBySender && m.IsPurgedByReceiver)
                .ExecuteDeleteAsync();

            return targetIds.Count;
        }

        // İşlemden sonra kullanıcıyı geldiği listeye döndür (sadece izinli sayfalar → open-redirect yok)
        private IActionResult RedirectBack(string? returnTo, string? search) => returnTo switch
        {
            nameof(Sendbox) => RedirectToAction(nameof(Sendbox), new { search }),
            nameof(Starred) => RedirectToAction(nameof(Starred)),
            nameof(Trash) => RedirectToAction(nameof(Trash)),
            _ => RedirectToAction(nameof(Inbox), new { search })
        };

        // =====================================================================
        // CASE 11 — Etiketler (kişiye özel)
        // =====================================================================

        // Etikete göre listeleme: /Message/Label/3
        [HttpGet]
        public async Task<IActionResult> Label(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryID == id);
            if (category == null) return NotFound();

            // Bana gelen (alıcı etiketim) + benim gönderdiğim (gönderen etiketim) mesajlar
            var messages = await (
                from m in _context.Messages
                where !m.IsDraft &&
                      ((m.ReceiverEmail == email && m.ReceiverDeletedAt == null && (m.ReceiverCategoryId ?? m.CategoryId) == id) ||
                       (m.SenderEmail == email && m.ReceiverEmail != email && m.SenderDeletedAt == null && m.CategoryId == id))
                let incoming = m.ReceiverEmail == email
                let contactEmail = incoming ? m.SenderEmail : m.ReceiverEmail
                let c = _context.Users.Where(u => u.Email == contactEmail).OrderBy(u => u.Id).FirstOrDefault()
                orderby m.SendDate descending
                select new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    ContactEmail = contactEmail,
                    ContactName = c != null ? c.Name : null,
                    ContactSurname = c != null ? c.Surname : null,
                    ContactImageUrl = c != null ? c.ImageUrl : null,
                    Subject = m.Subject,
                    Preview = m.MessageDetail.Length > PreviewLength
                        ? m.MessageDetail.Substring(0, PreviewLength) + "…"
                        : m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = incoming ? m.IsRead : true,
                    CategoryName = category.CategoryName,
                    IsStarred = incoming ? m.IsStarredByReceiver : m.IsStarredBySender,
                    IsIncoming = incoming
                })
                .AsNoTracking()
                .ToListAsync();

            return View(new LabelViewModel
            {
                Label = new LabelOption { Id = category.CategoryID, Name = category.CategoryName, Count = messages.Count },
                Messages = messages,
                Labels = await GetLabelsAsync()
            });
        }

        // Seçili mesajların etiketini değiştir — sadece KENDİ tarafımı
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeLabel(int[] ids, int categoryId, string? returnTo, string? search, int? labelId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.CategoryID == categoryId);
            if (category == null) return BadRequest();

            if (ids.Length > 0)
            {
                // Alıcıysam alıcı etiketimi değiştiririm → gönderenin etiketi ETKİLENMEZ
                int a = await _context.Messages
                    .Where(m => ids.Contains(m.MessageId) && !m.IsDraft && m.ReceiverEmail == email && !m.IsPurgedByReceiver)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReceiverCategoryId, (int?)categoryId));

                // Göndericiysem kendi (gönderen) etiketimi değiştiririm → alıcının etiketi ETKİLENMEZ
                int b = await _context.Messages
                    .Where(m => ids.Contains(m.MessageId) && !m.IsDraft && m.SenderEmail == email && !m.IsPurgedBySender)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.CategoryId, categoryId));

                if (a + b > 0)
                    TempData["MailToast"] = $"{Math.Max(a, b)} mesaj “{category.CategoryName}” olarak etiketlendi 🏷";
            }

            if (returnTo == "MessageDetail" && ids.Length == 1)
                return RedirectToAction(nameof(MessageDetail), new { id = ids[0] });
            if (returnTo == nameof(Label) && labelId.HasValue)
                return RedirectToAction(nameof(Label), new { id = labelId });

            return RedirectBack(returnTo, search);
        }

        // Etiket menüleri için tüm etiketler (standart sırayla)
        private async Task<List<LabelOption>> GetLabelsAsync()
        {
            var list = await _context.Categories
                .AsNoTracking()
                .Select(c => new LabelOption { Id = c.CategoryID, Name = c.CategoryName })
                .ToListAsync();

            return list.OrderBy(l => MailDisplayHelper.LabelOrder(l.Name)).ThenBy(l => l.Name).ToList();
        }

        // =====================================================================
        // CASE 08 — Taslaklar
        // =====================================================================
        [HttpGet]
        public async Task<IActionResult> Drafts()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var email = user.Email!;

            var drafts = await (
                from m in _context.Messages
                where m.SenderEmail == email && m.IsDraft
                let r = _context.Users.Where(u => u.Email == m.ReceiverEmail).OrderBy(u => u.Id).FirstOrDefault()
                orderby m.SendDate descending                         // Son düzenlenen en üstte
                select new MessageListItemViewModel
                {
                    MessageId = m.MessageId,
                    ContactEmail = m.ReceiverEmail,
                    ContactName = r != null ? r.Name : null,
                    ContactSurname = r != null ? r.Surname : null,
                    ContactImageUrl = r != null ? r.ImageUrl : null,
                    Subject = m.Subject,
                    Preview = m.MessageDetail.Length > PreviewLength
                        ? m.MessageDetail.Substring(0, PreviewLength) + "…"
                        : m.MessageDetail,
                    SendDate = m.SendDate,
                    IsRead = true,
                    CategoryName = m.Category.CategoryName
                })
                .AsNoTracking()
                .ToListAsync();

            return View(drafts);
        }

        // Taslakları KALICI olarak sil (taslaklar çöp kutusuna gitmez)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDrafts(int[] ids)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            if (ids.Length > 0)
            {
                // Sadece kullanıcının KENDİ taslakları silinebilir
                int deleted = await _context.Messages
                    .Where(m => ids.Contains(m.MessageId) && m.SenderEmail == user.Email && m.IsDraft)
                    .ExecuteDeleteAsync();

                TempData["MailToast"] = $"{deleted} taslak silindi.";
            }
            return RedirectToAction(nameof(Drafts));
        }

        // Taslak kaydetme: gönderimden farklı olarak alanlar boş olabilir, alıcı kontrolü yapılmaz
        private async Task<IActionResult> SaveDraftAsync(CreateMessageViewModel model, AppUser user)
        {
            ModelState.Clear();   // Gönderim kuralları (zorunlu alanlar) taslak için geçerli değil

            if (model.ReceiverEmail.Length == 0 && model.Subject.Length == 0 && string.IsNullOrWhiteSpace(model.MessageDetail))
                ModelState.AddModelError(string.Empty, "Boş bir taslak kaydedilemez. En az bir alanı doldur.");
            if (model.ReceiverEmail.Length > 100)
                ModelState.AddModelError(nameof(model.ReceiverEmail), "E-posta en fazla 100 karakter olabilir.");
            if (model.Subject.Length > 150)
                ModelState.AddModelError(nameof(model.Subject), "Konu en fazla 150 karakter olabilir.");
            if (model.MessageDetail.Length > 5000)
                ModelState.AddModelError(nameof(model.MessageDetail), "Mesaj en fazla 5000 karakter olabilir.");

            // Kategori geçersizse varsayılana düş
            if (!model.CategoryId.HasValue || !await _context.Categories.AnyAsync(c => c.CategoryID == model.CategoryId))
            {
                model.CategoryId = await _context.Categories
                    .OrderBy(c => c.CategoryName == "Diğer" ? 0 : 1).ThenBy(c => c.CategoryID)
                    .Select(c => (int?)c.CategoryID)
                    .FirstOrDefaultAsync();
                if (!model.CategoryId.HasValue)
                    ModelState.AddModelError(string.Empty, "Taslak kaydı için en az bir kategori tanımlı olmalı.");
            }

            if (!ModelState.IsValid)
            {
                await FillComposeAsync(model, user);
                return View("CreateMessage", model);
            }

            Message draft;
            if (model.DraftId.HasValue)
            {
                var existing = await _context.Messages
                    .FirstOrDefaultAsync(m => m.MessageId == model.DraftId && m.SenderEmail == user.Email && m.IsDraft);
                if (existing == null) return NotFound();
                draft = existing;
            }
            else
            {
                draft = new Message { SenderEmail = user.Email!, IsDraft = true };
                _context.Messages.Add(draft);
            }

            draft.ReceiverEmail = model.ReceiverEmail;
            draft.Subject = model.Subject;
            draft.MessageDetail = model.MessageDetail;
            draft.CategoryId = model.CategoryId!.Value;
            draft.SendDate = DateTime.Now;     // Son düzenleme zamanı
            draft.IsRead = false;
            draft.IsDraft = true;

            await _context.SaveChangesAsync();

            TempData["MailToast"] = model.DraftId.HasValue ? "Taslak güncellendi 💾" : "Taslak kaydedildi 💾";
            return RedirectToAction(nameof(Drafts));
        }

        private Task<Message?> FindOwnDraftAsync(int id, string email) =>
            _context.Messages.AsNoTracking()
                .FirstOrDefaultAsync(m => m.MessageId == id && m.SenderEmail == email && m.IsDraft);

        // Alıcı alanından çıkınca anlık kontrol (JSON). Sadece giriş yapmış kullanıcılar çağırabilir.
        [HttpGet]
        public async Task<IActionResult> CheckRecipient(string email)
        {
            email = email?.Trim() ?? string.Empty;
            if (email.Length == 0 || email.Length > 100) return Json(new { exists = false });

            var receiver = await _context.Users
                .Where(u => u.Email == email)
                .OrderBy(u => u.Id)
                .Select(u => new { u.Name, u.Surname })
                .FirstOrDefaultAsync();

            return Json(new { exists = receiver != null, fullName = receiver == null ? null : $"{receiver.Name} {receiver.Surname}" });
        }

        // Form ekranında gösterilecek bilgiler (gönderen, kategori listesi, yanıtlanan mesaj)
        private async Task FillComposeAsync(CreateMessageViewModel model, AppUser user)
        {
            model.SenderDisplay = $"{user.Name} {user.Surname} <{user.Email}>";

            // Yanıt/iletme banner'ı için kaynak mesaj (yine sahiplik kontrolüyle)
            if (model.Mode != ComposeMode.New && model.SourceMessageId.HasValue)
            {
                var source = await FindOwnMessageAsync(model.SourceMessageId.Value, user.Email!);
                if (source == null)
                {
                    model.Mode = ComposeMode.New;
                    model.SourceMessageId = null;
                }
                else
                {
                    var names = await GetFullNamesAsync(source.SenderEmail);
                    model.SourceSubject = source.Subject;
                    model.SourcePerson = names.GetValueOrDefault(source.SenderEmail, source.SenderEmail);
                }
            }

            var categories = (await _context.Categories.AsNoTracking().ToListAsync())
                .OrderBy(c => MailDisplayHelper.LabelOrder(c.CategoryName)).ThenBy(c => c.CategoryName)
                .ToList();

            // Seçim yoksa "Diğer" (yoksa ilk kategori) varsayılan olsun
            model.CategoryId ??= categories.FirstOrDefault(c => c.CategoryName == "Diğer")?.CategoryID
                                 ?? categories.FirstOrDefault()?.CategoryID;

            model.Categories = categories
                .Select(c => new SelectListItem(c.CategoryName, c.CategoryID.ToString(), c.CategoryID == model.CategoryId))
                .ToList();
        }

        // ---------------------------------------------------------------------
        // Yardımcılar
        // ---------------------------------------------------------------------

        // Kullanıcının gönderdiği VEYA aldığı mesaj; değilse null (başkasının mesajına erişim yok)
        private Task<Message?> FindOwnMessageAsync(int id, string email) =>
            _context.Messages.AsNoTracking()
                .FirstOrDefaultAsync(m => m.MessageId == id && !m.IsDraft &&
                                          ((m.ReceiverEmail == email && !m.IsPurgedByReceiver) ||
                                           (m.SenderEmail == email && !m.IsPurgedBySender)));

        // E-posta → "Ad Soyad" sözlüğü (aynı e-postada birden fazla kayıt olsa da patlamaz)
        private async Task<Dictionary<string, string>> GetFullNamesAsync(params string[] emails)
        {
            var users = await _context.Users
                .Where(u => u.Email != null && emails.Contains(u.Email))
                .OrderBy(u => u.Id)
                .Select(u => new { u.Email, u.Name, u.Surname })
                .AsNoTracking()
                .ToListAsync();

            return users
                .GroupBy(u => u.Email!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => $"{g.First().Name} {g.First().Surname}", StringComparer.OrdinalIgnoreCase);
        }

        // "Ynt: Ynt: Ynt: ..." zincirini önler, konu sınırını (150) aşmaz
        private static string WithPrefix(string prefix, string subject)
        {
            var result = subject.StartsWith(prefix.Trim(), StringComparison.OrdinalIgnoreCase) ? subject : prefix + subject;
            return result.Length > 150 ? result[..150] : result;
        }

        // Alıntı + başlık mesaj sınırını (5000) aşarsa alıntıyı kısaltır
        private static string FitBody(string header, string original)
        {
            const int max = 5000;
            int room = max - header.Length;
            if (original.Length > room) original = original[..Math.Max(0, room - 20)] + "\n[…kısaltıldı]";
            return header + original;
        }
    }
}
