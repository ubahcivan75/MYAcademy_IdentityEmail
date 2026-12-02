namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Etiket menüleri ve sidebar için hafif etiket bilgisi.</summary>
    public class LabelOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
