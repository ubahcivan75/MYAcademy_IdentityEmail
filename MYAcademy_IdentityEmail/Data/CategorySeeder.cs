using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Helpers;

namespace MYAcademy_IdentityEmail.Data
{
    /// <summary>
    /// Uygulama açılırken standart etiketlerin (İş, Kişisel, Önemli, Eğitim, Finans, Diğer)
    /// veritabanında olduğundan emin olur. Eksik olanı ekler, var olana dokunmaz (tekrar çalışması güvenli).
    /// </summary>
    public static class CategorySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<EmailContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("CategorySeeder");

            try
            {
                var existing = await context.Categories.Select(c => c.CategoryName).ToListAsync();
                var missing = MailDisplayHelper.StandardLabels
                    .Where(name => !existing.Contains(name, StringComparer.OrdinalIgnoreCase))
                    .Select(name => new Category { CategoryName = name })
                    .ToList();

                if (missing.Count > 0)
                {
                    context.Categories.AddRange(missing);
                    await context.SaveChangesAsync();
                    logger.LogInformation("{Count} standart etiket eklendi.", missing.Count);
                }

                // Birleştirilecek etiketler: eskisindeki mesajlar yenisine taşınır, eskisi silinir
                await MergeAsync(context, logger);

                // Eski mesajlarda alıcı etiketi boşsa gönderenin etiketiyle başlat
                await context.Messages
                    .Where(m => m.ReceiverCategoryId == null && !m.IsDraft)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.ReceiverCategoryId, m => (int?)m.CategoryId));
            }
            catch (Exception ex)
            {
                // Migration henüz uygulanmadıysa uygulama yine de açılsın
                logger.LogWarning(ex, "Etiketler hazırlanamadı. 'Update-Database' çalıştırıldı mı?");
            }
        }

        // "Eski ad" → "Yeni ad". Yeni birleştirme gerekirse buraya bir satır eklemek yeterli.
        private static readonly Dictionary<string, string> Merges = new()
        {
            ["İş ve Kariyer"] = "İş",
        };

        private static async Task MergeAsync(EmailContext context, ILogger logger)
        {
            var all = await context.Categories.ToListAsync();
            Category? Find(string name) => all.FirstOrDefault(c => string.Equals(c.CategoryName?.Trim(), name, StringComparison.OrdinalIgnoreCase));

            foreach (var (fromName, toName) in Merges)
            {
                var from = Find(fromName);
                var to = Find(toName);
                if (from == null || to == null || from.CategoryID == to.CategoryID) continue;

                await using var tx = await context.Database.BeginTransactionAsync();

                // Gönderen etiketi ve alıcı etiketi — ikisi de taşınır
                int a = await context.Messages.Where(m => m.CategoryId == from.CategoryID)
                    .ExecuteUpdateAsync(x => x.SetProperty(m => m.CategoryId, to.CategoryID));
                int b = await context.Messages.Where(m => m.ReceiverCategoryId == from.CategoryID)
                    .ExecuteUpdateAsync(x => x.SetProperty(m => m.ReceiverCategoryId, (int?)to.CategoryID));

                await context.Categories.Where(c => c.CategoryID == from.CategoryID).ExecuteDeleteAsync();
                await tx.CommitAsync();

                logger.LogInformation("'{From}' etiketi '{To}' ile birleştirildi ({A}+{B} mesaj taşındı).", fromName, toName, a, b);
            }
        }
    }
}
