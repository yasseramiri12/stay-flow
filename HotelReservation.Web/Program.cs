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
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

static bool IsPlaceholder(string? value) =>
    string.IsNullOrWhiteSpace(value)
    || value.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
    || value.Contains("REPLACE_WITH", StringComparison.OrdinalIgnoreCase)
    || value.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);

// Configuration (Environment Variables / User Secrets / appsettings.json)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (IsPlaceholder(connectionString) && !builder.Environment.IsEnvironment("Testing"))
{
    // Note: WebApplicationFactory tests may replace repositories in memory without setting DefaultConnection.
    connectionString ??= string.Empty;
}

var qrSecretKey = builder.Configuration["QrSecurity:SecretKey"];
if (IsPlaceholder(qrSecretKey) || qrSecretKey!.Length < 16)
    throw new InvalidOperationException("La clé 'QrSecurity:SecretKey' est manquante, invalide ou trop courte (minimum 16 caractères).");

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (IsPlaceholder(jwtOptions.Key) || jwtOptions.Key.Length < 32)
    throw new InvalidOperationException("La clé 'Jwt:Key' est manquante, invalide ou trop courte (minimum 32 caractères).");

var smtpOptions = builder.Configuration.GetSection("Smtp").Get<SmtpOptions>() ?? new SmtpOptions();
var bootstrapAdminOptions = builder.Configuration.GetSection("BootstrapAdmin").Get<AdminBootstrapOptions>() ?? new AdminBootstrapOptions();

// Reverse proxy headers (Nginx -> Kestrel HTTP)
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor
                             | ForwardedHeaders.XForwardedProto
                             | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Infrastructure (ADO.NET, sécurité, messagerie, seeding)
builder.Services.AddScoped(_ =>
{
    if (IsPlaceholder(connectionString))
        throw new InvalidOperationException("La chaîne de connexion 'DefaultConnection' est manquante ou non configurée.");
    return new MySqlConnectionContext(connectionString!);
});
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
builder.Services.AddSingleton(bootstrapAdminOptions);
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
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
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

// Initialisation des données (provisionnement admin initial + catalogue si vide)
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
        logger.LogWarning(ex, "Impossible d'exécuter DatabaseSeeder au démarrage (vérifiez la configuration ou la connexion MySQL).");
    }
}

app.UseForwardedHeaders();

var rawPathBase = (builder.Configuration["ReverseProxy:PathBase"] ?? string.Empty).Trim();
var normalizedPathBase = string.IsNullOrEmpty(rawPathBase) || rawPathBase == "/"
    ? string.Empty
    : "/" + rawPathBase.Trim('/');

if (!string.IsNullOrEmpty(normalizedPathBase))
{
    // Rediriger /stayflow (sans slash final) vers /stayflow/ pour cohérence des URLs relatives et du routeur SPA
    app.Use(async (context, next) =>
    {
        if (string.Equals(context.Request.Path.Value, normalizedPathBase, StringComparison.OrdinalIgnoreCase))
        {
            var target = $"{normalizedPathBase}/{context.Request.QueryString}";
            context.Response.Redirect(target, permanent: false);
            return;
        }
        await next();
    });

    app.UsePathBase(normalizedPathBase);
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("v1/swagger.json", "StayFlow HotelReservation API v1");
    });
}

if (builder.Configuration.GetValue("ReverseProxy:UseHttpsRedirection", false))
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

var spaDir = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "app");
if (Directory.Exists(spaDir))
{
    var spaProvider = new PhysicalFileProvider(spaDir);
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = spaProvider,
        RequestPath = ""
    });

    // En développement local sans PathBase, servir également /stayflow/* si le bundle de production est présent dans wwwroot/app
    if (string.IsNullOrEmpty(normalizedPathBase))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = spaProvider,
            RequestPath = "/stayflow"
        });
    }
}

app.UseRouting();

app.UseCors("Front");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", async (IServiceProvider sp, CancellationToken ct) =>
{
    // Si IUnitOfWork est implémenté par MySqlConnectionContext, vérifier réellement la connexion MySQL
    var uow = sp.GetService<IUnitOfWork>();
    if (uow is MySqlConnectionContext db)
    {
        try
        {
            await using var cmd = await db.CreateCommandAsync("SELECT 1", ct);
            await cmd.ExecuteScalarAsync(ct);
        }
        catch
        {
            return Results.Json(new { status = "Unhealthy", database = "Unreachable" }, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
    return Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });
}).AllowAnonymous();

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
            await context.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Ressource introuvable",
                    Detail = "Aucun point de terminaison ne correspond à cette URL.",
                    Instance = context.Request.Path
                },
                options: null,
                contentType: "application/problem+json");
            return;
        }

        if (Path.HasExtension(context.Request.Path.Value))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.Headers.CacheControl = "no-cache";
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(spaIndex);
    });
}

app.Run();

public partial class Program { }
