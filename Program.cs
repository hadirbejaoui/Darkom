<<<<<<< HEAD
﻿using Darna.Data;
using Darna.Models;
using Darna.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
=======
using System.Globalization;
using Darna.Data;
using Darna.Services;
>>>>>>> feature/properties-search
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

<<<<<<< HEAD
// Protection anti-CSRF sur tous les formulaires POST
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Base de données
=======
// Dates en français, mais point comme séparateur décimal (comme les champs "number" du navigateur)
var culture = new CultureInfo("fr-FR");
culture.NumberFormat.NumberDecimalSeparator = ".";
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// Licence gratuite de la bibliothèque PDF (étudiants et petites structures)
QuestPDF.Settings.License = LicenseType.Community;

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<PropertyService>();
builder.Services.AddScoped<ImageService>();

// Session : sert à mémoriser l'utilisateur connecté
builder.Services.AddSession();
>>>>>>> feature/properties-search
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity (utilisateurs + rôles)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Pages de redirection
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Une suspension ou un changement de rôle s'applique dès la requête suivante
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

// Mon service
builder.Services.AddScoped<IUserService, UserService>();

// Personne 5 : notifications (utilisable par toute l'équipe)
builder.Services.AddScoped<INotificationService, NotificationService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
<<<<<<< HEAD
app.UseAuthentication();   // AVANT UseAuthorization
=======
app.UseSession();

// Nécessaire pour afficher les images envoyées pendant que l'application tourne
app.UseStaticFiles();

>>>>>>> feature/properties-search
app.UseAuthorization();
app.MapStaticAssets();

// Route pour l'espace Admin
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Mise à jour de la base, puis création des rôles et de l'admin
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

app.Run();
