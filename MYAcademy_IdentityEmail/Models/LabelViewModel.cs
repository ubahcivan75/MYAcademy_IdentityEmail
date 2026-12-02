namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Etikete göre listeleme sayfası (/Message/Label/3)</summary>
    public class LabelViewModel
    {
        public LabelOption Label { get; set; } = new();
        public List<MessageListItemViewModel> Messages { get; set; } = new();
        public List<LabelOption> Labels { get; set; } = new();
    }
}
