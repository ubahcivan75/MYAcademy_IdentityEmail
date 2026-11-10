using Azure.Core.Pipeline;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmail.Entities;

namespace MYAcademy_IdentityEmail.Context
{
    public class EmailContext:IdentityDbContext<AppUser>
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer("server=(local)\\SQLEXPRESS;Database=IdentityEmailDbNight;integrated security=true; trust server certificate=true;");
           
        }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Category> Categories { get; set; }

    }
}
