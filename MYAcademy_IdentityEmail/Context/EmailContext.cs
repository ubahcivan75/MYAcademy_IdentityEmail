using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Context
{
    public class EmailContext : IdentityDbContext<AppUser>
    {
        // CASE 16 — Bağlantı ayarı artık kodda değil: Program.cs → AddDbContext + appsettings.json
        public EmailContext(DbContextOptions<EmailContext> options) : base(options)
        {
        }

        public DbSet<Message> Messages { get; set; }
        public DbSet<Category> Categories { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);   // Identity tabloları için ŞART

            // Message → Category iki kez bağlanıyor; EF'e hangisinin hangisi olduğunu söylüyoruz.
            builder.Entity<Message>()
                .HasOne(m => m.Category)
                .WithMany(c => c.Messages)
                .HasForeignKey(m => m.CategoryId);

            // Alıcının etiketi. SQL Server "birden fazla cascade yolu" hatası vermesin diye Restrict.
            builder.Entity<Message>()
                .HasOne(m => m.ReceiverCategory)
                .WithMany()
                .HasForeignKey(m => m.ReceiverCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }
}
