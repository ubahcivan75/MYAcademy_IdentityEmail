using System.Globalization;

namespace MYAcademy_IdentityEmail.Helpers
{
    /// <summary>Mesaj listelerinde ortak kullanılan görünüm yardımcıları (Inbox, Sendbox, Detay...).</summary>
    public static class MailDisplayHelper
    {
        public static readonly CultureInfo Tr = new("tr-TR");

        private static readonly string[] AvatarClasses =
            { "avatar-sage", "avatar-mist", "avatar-sand", "avatar-peach", "avatar-stone", "avatar-rose" };

        /// <summary>"Ayşe Demir" → "AD"</summary>
        public static string Initials(string? name)
        {
            var parts = (name ?? "").Split(new[] { ' ', '.', '_', '@' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpper(Tr);
            return $"{parts[0][0]}{parts[^1][0]}".ToUpper(Tr);
        }

        /// <summary>Aynı e-posta her zaman aynı avatar rengini alır.</summary>
        public static string AvatarClass(string? email)
        {
            var sum = (email ?? "").Sum(c => (int)c);
            return AvatarClasses[sum % AvatarClasses.Length];
        }

        /// <summary>Bugün → 09:42, dün → Dün, bu yıl → 9 Kas, eski → 9 Kas 2025</summary>
        public static string FormatDate(DateTime date)
        {
            var today = DateTime.Today;
            if (date.Date == today) return date.ToString("HH:mm", Tr);
            if (date.Date == today.AddDays(-1)) return "Dün";
            if (date.Year == today.Year) return date.ToString("d MMM", Tr);
            return date.ToString("d MMM yyyy", Tr);
        }

        public static string FullDate(DateTime date) => date.ToString("d MMMM yyyy, dddd HH:mm", Tr);

        /// <summary>Case 11 — Sistemdeki standart etiketler (bu sırayla gösterilir).</summary>
        public static readonly string[] StandardLabels = { "İş", "Kişisel", "Önemli", "Eğitim", "Finans", "Diğer" };

        private const string OtherLabel = "Diğer";

        /// <summary>
        /// Sıralama: standart etiketler (İş → Finans) → sonradan eklenen etiketler (alfabetik) → "Diğer" EN SONDA.
        /// </summary>
        public static int LabelOrder(string? name)
        {
            var n = name?.Trim();
            if (string.Equals(n, OtherLabel, StringComparison.OrdinalIgnoreCase)) return 1000;
            var i = Array.FindIndex(StandardLabels, l => string.Equals(l, n, StringComparison.OrdinalIgnoreCase));
            return i < 0 ? 100 : i;
        }

        // Sonradan eklenen etiketler için anahtar kelime → ikon eşleşmesi
        private static readonly (string[] Keywords, string Icon)[] KeywordIcons =
        {
            (new[] { "kariyer", "iş ilan", "mülakat" },            "bi-briefcase-fill"),
            (new[] { "proje", "görev" },                            "bi-kanban-fill"),
            (new[] { "toplantı", "etkinlik", "takvim", "randevu" }, "bi-calendar-event-fill"),
            (new[] { "aile", "ev" },                                "bi-house-heart-fill"),
            (new[] { "arkadaş", "sosyal", "topluluk" },             "bi-people-fill"),
            (new[] { "sağlık", "hastane", "doktor" },               "bi-heart-pulse-fill"),
            (new[] { "spor", "fitness" },                           "bi-trophy-fill"),
            (new[] { "seyahat", "tatil", "gezi", "uçuş" },          "bi-airplane-fill"),
            (new[] { "alışveriş", "sipariş", "kargo" },             "bi-bag-fill"),
            (new[] { "fatura", "ödeme", "banka", "para" },          "bi-receipt"),
            (new[] { "okul", "ders", "kurs", "sınav" },             "bi-book-fill"),
            (new[] { "teknoloji", "yazılım", "kod" },               "bi-cpu-fill"),
            (new[] { "haber", "bülten", "duyuru" },                 "bi-newspaper"),
            (new[] { "destek", "yardım" },                          "bi-life-preserver"),
            (new[] { "acil", "kritik" },                            "bi-lightning-charge-fill"),
            (new[] { "fikir", "not" },                              "bi-lightbulb-fill"),
            (new[] { "müşteri", "satış" },                          "bi-graph-up-arrow"),
            (new[] { "hobi", "müzik", "film", "oyun" },             "bi-music-note-beamed"),
        };

        // Hiçbir kelimeye uymayan etiketler: isme göre HEP AYNI ikon/renk (rastgele değil)
        private static readonly string[] FallbackIcons =
            { "bi-bookmark-star-fill", "bi-flag-fill", "bi-gem", "bi-puzzle-fill", "bi-palette-fill", "bi-compass-fill" };

        private static int StableIndex(string name, int length) =>
            Math.Abs(name.Aggregate(17, (h, c) => unchecked(h * 31 + c))) % length;

        /// <summary>Etiket adına göre Bootstrap ikonu.</summary>
        public static string LabelIcon(string? categoryName)
        {
            var n = categoryName?.Trim().ToLower(Tr) ?? "";
            switch (n)
            {
                case "iş": return "bi-briefcase-fill";
                case "kişisel": return "bi-person-heart";
                case "önemli": return "bi-exclamation-diamond-fill";
                case "eğitim": return "bi-mortarboard-fill";
                case "finans": return "bi-cash-coin";
                case "diğer": case "": return "bi-three-dots";
            }

            foreach (var (keywords, icon) in KeywordIcons)
                if (keywords.Any(k => n.Contains(k)))
                    return icon;

            return FallbackIcons[StableIndex(n, FallbackIcons.Length)];
        }

        /// <summary>Kategori adına göre etiket rengi. Standart dışı etiketler 6 ek renkten birini alır.</summary>
        public static string LabelClass(string? categoryName)
        {
            var n = categoryName?.Trim().ToLower(Tr) ?? "";
            return n switch
            {
                "iş" => "label-work",
                "kişisel" => "label-personal",
                "önemli" => "label-important",
                "finans" or "fatura" => "label-invoice",
                "eğitim" or "destek" => "label-support",
                "diğer" or "" => "label-other",
                _ => $"label-x{StableIndex(n, 6) + 1}"     // label-x1 … label-x6
            };
        }
    }
}
