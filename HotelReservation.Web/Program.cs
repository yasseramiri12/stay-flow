using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Alertes;
using HotelReservation.Application.Auth;
using HotelReservation.Application.Gestion;
using HotelReservation.Application.Notifications;
using HotelReservation.Application.Paiements;
using HotelReservation.Application.Queries;
using HotelReservation.Application.Reservations;
using HotelReservation.Application.Tarification;
using HotelReservation.Infrastructure.Data;
using HotelReservation.Infrastructure.Messaging;
using HotelReservation.Infrastructure.Repositories;
using HotelReservation.Infrastructure.Security;
using HotelReservation.Web.Workers;

var builder = WebApplication.CreateBuilder(args);

// Base de données MySQL (ADO.NET / MySqlConnector)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est manquante.");

var qrSecretKey = builder.Configuration["QrSecurity:SecretKey"]
    ?? "StayFlow-Dev-HMAC-Secret-Key-Change-In-Prod-2026";

var smtpOptions = builder.Configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();

// Infrastructure (ADO.NET, sécurité, messagerie, seeding)
builder.Services.AddScoped(_ => new MySqlConnectionContext(connectionString));
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<MySqlConnectionContext>());
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IEmployeRepository, EmployeRepository>();
builder.Services.AddScoped<ITypeChambreRepository, TypeChambreRepository>();
builder.Services.AddScoped<IChambreRepository, ChambreRepository>();
builder.Services.AddScoped<INuitChambreRepository, NuitChambreRepository>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IPaiementRepository, PaiementRepository>();
builder.Services.AddScoped<IEmailOutboxRepository, EmailOutboxRepository>();
builder.Services.AddScoped<IAlerteRepository, AlerteRepository>();

builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<IJetonQrService>(_ => new HmacJetonQrService(qrSecretKey));
builder.Services.AddSingleton(smtpOptions);
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<DatabaseSeeder>();

// Services Application
builder.Services.AddScoped<MoteurTarification>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<SejourService>();
builder.Services.AddScoped<PaiementService>();
builder.Services.AddScoped<BonReservationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EmailOutboxService>();
builder.Services.AddScoped<AlerteService>();
builder.Services.AddScoped<HotelQueryService>();
builder.Services.AddScoped<GestionTypesChambreService>();
builder.Services.AddScoped<GestionChambresService>();
builder.Services.AddScoped<GestionClientsService>();
builder.Services.AddScoped<GestionEmployesService>();
builder.Services.AddScoped<ImportExportService>();

// Workers en arrière-plan
builder.Services.AddHostedService<EmailOutboxWorker>();
builder.Services.AddHostedService<AlerteWorker>();

// MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Initialisation des données (Admin, Réceptionniste, Types, Chambres, Règles)
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        await seeder.SeedAsync();
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Impossible d'exécuter DatabaseSeeder au démarrage (vérifiez la connexion MySQL).");
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
