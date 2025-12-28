using ECommerceApp.Data;
using ECommerceApp.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using System.Globalization;

// Configurer la licence QuestPDF (Indispensable)
QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// ========================================================================
// CONFIGURATION DE LA CULTURE PERSONNALISÉE
// Dates en français (fr-FR) + Devise en Dirham (DH)
// ========================================================================
var customCulture = new CultureInfo("fr-FR");

// Configurer le format de devise pour le Dirham marocain
customCulture.NumberFormat.CurrencySymbol = "DH";
customCulture.NumberFormat.CurrencyDecimalDigits = 2;
customCulture.NumberFormat.CurrencyDecimalSeparator = ",";
customCulture.NumberFormat.CurrencyGroupSeparator = " ";
customCulture.NumberFormat.CurrencyPositivePattern = 3; // n DH (nombre + symbole)
customCulture.NumberFormat.CurrencyNegativePattern = 8; // -n DH

// Appliquer cette culture à toute l'application
CultureInfo.DefaultThreadCurrentCulture = customCulture;
CultureInfo.DefaultThreadCurrentUICulture = customCulture;

// Configuration pour ASP.NET Core
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(customCulture);
    options.SupportedCultures = new List<CultureInfo> { customCulture };
    options.SupportedUICultures = new List<CultureInfo> { customCulture };
});

builder.Services.AddTransient<ECommerceApp.Services.IEmailService, ECommerceApp.Services.EmailService>();
builder.Services.AddScoped<ECommerceApp.Services.IPdfService, ECommerceApp.Services.PdfService>();

// Configuration
var configuration = builder.Configuration;

// DBContext avec SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

// Authentication avec cookies
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? Microsoft.AspNetCore.Http.CookieSecurePolicy.None
            : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
    });

// Autorisation avec politiques
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("ClientOnly", policy => policy.RequireRole("Client"));
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
});

// Session (optionnel, utile pour panier invité)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".ECommerce.Session";
});

// MVC avec support des Areas et Razor Pages
builder.Services.AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        options.ViewLocationFormats.Add("/Areas/{2}/Views/{1}/{0}.cshtml");
        options.ViewLocationFormats.Add("/Areas/{2}/Views/Shared/{0}.cshtml");
        options.ViewLocationFormats.Add("/Views/Shared/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Areas/{2}/Views/{1}/{0}.cshtml");
        options.AreaViewLocationFormats.Add("/Areas/{2}/Views/Shared/{0}.cshtml");
    });

// Ajouter les services HttpContextAccessor pour accéder à HttpContext dans les services
builder.Services.AddHttpContextAccessor();

// Ajouter les services de mémoire cache pour les données fréquentes
builder.Services.AddMemoryCache();

// Configuration pour le chat bot (si utilisé)
builder.Services.Configure<GroqSettings>(configuration.GetSection("Groq"));

var app = builder.Build();

// Appliquer la localisation personnalisée
app.UseRequestLocalization();

// Middleware de développement
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Middleware standards
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Middleware pour gérer l'area admin
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/Admin", StringComparison.OrdinalIgnoreCase))
    {
        if (!context.User.Identity.IsAuthenticated)
        {
            context.Response.Redirect("/Account/Login?returnUrl=" + context.Request.Path);
            return;
        }

        if (!context.User.IsInRole("Admin"))
        {
            context.Response.Redirect("/Account/AccessDenied");
            return;
        }
    }

    await next();
});

// Routes personnalisées
app.MapControllerRoute(
    name: "areaRoute",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "products",
    pattern: "Produits/{action=Index}/{id?}",
    defaults: new { controller = "Produits" });

app.MapControllerRoute(
    name: "categories",
    pattern: "Categories/{action=Index}/{id?}",
    defaults: new { controller = "Categories" });

app.MapControllerRoute(
    name: "account",
    pattern: "Account/{action=Login}/{id?}",
    defaults: new { controller = "Account" });

app.MapControllerRoute(
    name: "cart",
    pattern: "Panier/{action=Index}/{id?}",
    defaults: new { controller = "Panier" });

app.MapControllerRoute(
    name: "checkout",
    pattern: "Checkout/{action=Index}/{id?}",
    defaults: new { controller = "Checkout" });

// Fallback route pour les pages non trouvées
app.MapFallbackToController("NotFound", "Home");

// Initialisation de la base de données avec meilleure gestion d'erreurs
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();

        logger.LogInformation("Vérification de la base de données...");

        if (context.Database.CanConnect())
        {
            logger.LogInformation("Base de données connectée avec succès.");

            // Ensure columns required by model exist to avoid runtime SqlException when columns added to model but no migration
            try
            {
                using (var conn = context.Database.GetDbConnection())
                {
                    await conn.OpenAsync();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"IF COL_LENGTH('Utilisateurs','PasswordResetToken') IS NULL
                                            BEGIN
                                                ALTER TABLE Utilisateurs ADD PasswordResetToken NVARCHAR(450) NULL;
                                            END";
                        await cmd.ExecuteNonQueryAsync();
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"IF COL_LENGTH('Utilisateurs','PasswordResetTokenExpiry') IS NULL
                                            BEGIN
                                                ALTER TABLE Utilisateurs ADD PasswordResetTokenExpiry DATETIME2 NULL;
                                            END";
                        await cmd.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Erreur lors de la vérification/création de colonnes additionnelles.");
            }

            // Appliquer les migrations pendantes si des migrations existent
            try
            {
                var pending = context.Database.GetPendingMigrations();
                if (pending.Any())
                {
                    logger.LogInformation("Application des migrations...");
                    await context.Database.MigrateAsync();
                    logger.LogInformation("Migrations appliquées avec succès.");
                }
                else
                {
                    logger.LogInformation("Aucune migration en attente.");
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Erreur lors de l'application des migrations (continuation sans échec)");
            }
        }
        else
        {
            logger.LogWarning("Impossible de se connecter à la base de données.");
            logger.LogInformation("Tentative de création de la base de données...");
            await context.Database.EnsureCreatedAsync();
            logger.LogInformation("Base de données créée avec succès.");
        }

        // Seed des données initiales
        await SeedDataAsync(context, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Erreur lors de l'initialisation de la base de données");
        logger.LogWarning("L'application continue malgré l'erreur d'initialisation de la base de données.");
    }
}

app.Run();

// Méthode pour initialiser les données de base
async Task SeedDataAsync(ApplicationDbContext context, ILogger logger)
{
    logger.LogInformation("Début de l'initialisation des données...");

    // Modes de livraison
    if (!context.ModesLivraison.Any())
    {
        context.ModesLivraison.AddRange(
            new ModeLivraison { Nom = "Standard", Frais = 30.00m, DelaiEstime = "3-5 jours ouvrables" },
            new ModeLivraison { Nom = "Express", Frais = 50.00m, DelaiEstime = "1-2 jours ouvrables" },
            new ModeLivraison { Nom = "Point Relais", Frais = 20.00m, DelaiEstime = "2-4 jours ouvrables" }
        );
        await context.SaveChangesAsync();
        logger.LogInformation("Modes de livraison ajoutés.");
    }
    else
    {
        logger.LogInformation("Les modes de livraison existent déjà.");
    }

    // Créer un admin par défaut
    if (!context.Utilisateurs.Any(u => u.Role == "Admin"))
    {
        var salt = GenerateSalt();
        var hashedPassword = HashPassword("Admin@123", salt);

        var admin = new Utilisateur
        {
            Nom = "Admin",
            Prenom = "Super",
            Email = "admin@ecommerce.ma",
            Telephone = "0600000000",
            MotDePasseHache = hashedPassword,
            SelMotDePasse = salt,
            Role = "Admin",
            EstActif = true,
            DateCreation = DateTime.Now
        };

        context.Utilisateurs.Add(admin);
        await context.SaveChangesAsync();
        logger.LogInformation("Admin par défaut créé.");
    }
    else
    {
        logger.LogInformation("L'utilisateur admin existe déjà.");
    }

    // Catégories par défaut
    if (!context.Categories.Any())
    {
        context.Categories.AddRange(
            new Categorie { Nom = "Électronique", Description = "Produits électroniques" },
            new Categorie { Nom = "Vêtements", Description = "Mode et habillement" },
            new Categorie { Nom = "Maison", Description = "Articles pour la maison" },
            new Categorie { Nom = "Livres", Description = "Livres et magazines" }
        );
        await context.SaveChangesAsync();
        logger.LogInformation("Catégories par défaut ajoutées.");
    }
    else
    {
        logger.LogInformation("Les catégories existent déjà.");
    }

    logger.LogInformation("Initialisation des données terminée.");
}

// Fonctions utilitaires pour le seeding
string GenerateSalt()
{
    byte[] saltBytes = new byte[32];
    using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
    {
        rng.GetBytes(saltBytes);
    }
    return Convert.ToBase64String(saltBytes);
}

string HashPassword(string password, string salt)
{
    using (var sha256 = System.Security.Cryptography.SHA256.Create())
    {
        var saltedPassword = password + salt;
        byte[] saltedPasswordBytes = System.Text.Encoding.UTF8.GetBytes(saltedPassword);
        byte[] hashBytes = sha256.ComputeHash(saltedPasswordBytes);
        return Convert.ToBase64String(hashBytes);
    }
}

// Classe pour les paramètres Groq (si utilisé)
public class GroqSettings
{
    public string ApiKey { get; set; }
    public string Model { get; set; }
}