using Microsoft.AspNetCore.Identity;
using MYAcademy_IdentityEmail.Context;
using MYAcademy_IdentityEmail.Entities;
using MYAcademy_IdentityEmail.Validations;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<EmailContext>();

// CASE 01 — Identity şifre politikası + Türkçe hata mesajları
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // Şifre kuralları (kayıt ekranındaki kural listesiyle birebir aynı)
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredUniqueChars = 4;

    // Aynı e-posta ile ikinci hesap açılamaz
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<EmailContext>()
.AddErrorDescriber<TurkishIdentityErrorDescriber>()
.AddDefaultTokenProviders();

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStatusCodePagesWithReExecute("/ErrorPages/Page{0}", "?statusCode={0}");

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
