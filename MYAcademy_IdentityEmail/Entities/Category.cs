namespace MYAcademy_IdentityEmail.Entities
{
    public class Category
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public List<Message> Messages { get; set; } = new();
    }
}
