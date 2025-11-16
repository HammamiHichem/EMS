using EMS.Data;
using Microsoft.EntityFrameworkCore;
using System; // Requis pour new Version()

var builder = WebApplication.CreateBuilder(args);

// 🔹 1. Connexion MySQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "server=localhost;database=emsdb;user=root;password=ton_mot_de_passe";

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));

// 📢 CONFIGURATION DE LA JOURNALISATION (LOGGING)
// C'est essentiel pour le débogage des erreurs de base de données (DbUpdateException)
builder.Logging.ClearProviders();
builder.Logging.AddConsole(); // Affiche les logs dans le terminal
builder.Logging.AddDebug(); // Affiche les logs dans la fenêtre de sortie de Visual Studio (ou autres IDE)

// 🔹 2. Ajouter la session AVANT le builder.Build()
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// ✅ 3. Ajouter l’accès au HttpContext
builder.Services.AddHttpContextAccessor();

// 🔹 4. Ajouter les vues MVC et les contrôleurs
builder.Services.AddControllersWithViews();

var app = builder.Build();

// 🔹 5. Créer la base de données au démarrage (si elle n’existe pas)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Attention : EnsureCreated() ignore les migrations et ne doit être utilisé que pour le prototypage.
    // Pour un schéma en production, utilisez 'db.Database.Migrate();' ou 'dotnet ef database update'.
    db.Database.EnsureCreated(); 
}

// 🔹 6. Configuration du pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 🔹 7. Activer la session AVANT l'autorisation
app.UseSession();

app.UseAuthorization();

// 🔹 8. Routes MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Admin}/{action=Index}/{id?}");

app.Run();