namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>CASE 15 — Tüm hata sayfaları tek bir view ile, koda göre farklı içerikle gösterilir.</summary>
    public class ErrorPageViewModel
    {
        public int StatusCode { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-exclamation-circle";
        public string Theme { get; set; } = "sage";           // sage | sky | lilac | rose | peach
        public string? OriginalPath { get; set; }             // Kullanıcının istediği adres
        public string? RequestId { get; set; }                // 500'de destek için iz numarası
        public bool IsAuthenticated { get; set; }
        public List<ErrorAction> Actions { get; set; } = new();
        public List<string> Tips { get; set; } = new();

        public string Digits => StatusCode.ToString();
    }

    public record ErrorAction(string Text, string Url, string Icon, bool Primary = false);
}
