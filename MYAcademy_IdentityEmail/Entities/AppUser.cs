using Microsoft.AspNetCore.Identity;

namespace MYAcademy_IdentityEmail.Entities
{
    public class AppUser : IdentityUser
    {
        public string Name { get; set; }
        public string Surname { get; set; }
        public string? ImageUrl { get; set; }
        public string? Description { get; set; }

        // CASE 02 — E-posta doğrulama
        public int? ValidCode { get; set; }
        public DateTime? ValidCodeExpireDate { get; set; }   // UTC
        public int ValidCodeFailCount { get; set; }
    }
}
