using System.Text;
using System.Text.Json.Serialization;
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
using HotelReservation.Web.Middleware;
using HotelReservation.Web.Services;
using HotelReservation.Web.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Configuration (User Secrets / Environment Variables / appsettings.json)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est manquante.");

var qrSecretKey = builder.Configuration["QrSecurity:SecretKey"]
    ?? throw new InvalidOperationException("La clé 'QrSecurity:SecretKey' est manquante.");

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
    throw new InvalidOperationException("La clé 'Jwt:Key' doit contenir au moins 32 caractères.");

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
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<JwtTokenService>();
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

// Authentification JWT Bearer
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

// CORS (dev frontend uniquement, lu depuis Cors:AllowedOrigins)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Front", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

// MVC + API JSON (enums en chaînes)
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Swagger (Development uniquement)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "StayFlow HotelReservation API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Entrez votre jeton JWT Bearer (sans le préfixe 'Bearer ')."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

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

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "StayFlow HotelReservation API v1");
    });
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

var spaDir = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "app");
if (Directory.Exists(spaDir))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(spaDir),
        RequestPath = ""
    });
}

app.UseRouting();

app.UseCors("Front");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "mvc",
    pattern: "Home/{action=Index}/{id?}",
    defaults: new { controller = "Home" });

var spaIndex = Path.Combine(spaDir, "index.html");
if (File.Exists(spaIndex))
{
    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/swagger"))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(spaIndex);
    });
}

app.Run();

public partial class Program { }
