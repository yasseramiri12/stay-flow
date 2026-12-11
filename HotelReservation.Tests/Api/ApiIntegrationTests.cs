using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace HotelReservation.Tests.Api;

public class HotelApiFactory : WebApplicationFactory<Program>
{
    public const string TestAdminEmail = "admin@test.local";
    public const string TestAdminPass = "TestOnly-FakeAdminPass-2026!";

    private readonly string _pathBase;
    private readonly bool _enableBootstrapAdmin;

    public FakeHotelStore Store { get; } = new();

    public HotelApiFactory(string pathBase = "", bool enableBootstrapAdmin = true)
    {
        _pathBase = pathBase;
        _enableBootstrapAdmin = enableBootstrapAdmin;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", "Integration-Test-JWT-Secret-Key-At-Least-32-Chars");
        builder.UseSetting("Jwt:Issuer", "StayFlow");
        builder.UseSetting("Jwt:Audience", "StayFlow.Api");
        builder.UseSetting("QrSecurity:SecretKey", "Integration-Test-QR-Secret-Key-2026");
        builder.UseSetting("ReverseProxy:PathBase", _pathBase);
        builder.UseSetting("BootstrapAdmin:Email", _enableBootstrapAdmin ? TestAdminEmail : "");
        builder.UseSetting("BootstrapAdmin:Password", _enableBootstrapAdmin ? TestAdminPass : "");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            services.RemoveAll<IUnitOfWork>();
            services.RemoveAll<IClientRepository>();
            services.RemoveAll<IEmployeRepository>();
            services.RemoveAll<ITypeChambreRepository>();
            services.RemoveAll<IChambreRepository>();
            services.RemoveAll<INuitChambreRepository>();
            services.RemoveAll<IReservationRepository>();
            services.RemoveAll<IPaiementRepository>();
            services.RemoveAll<IEmailOutboxRepository>();
            services.RemoveAll<IAlerteRepository>();
            services.RemoveAll<IEmailSender>();

            services.AddSingleton<IUnitOfWork>(Store);
            services.AddSingleton<IClientRepository>(Store);
            services.AddSingleton<IEmployeRepository>(Store);
            services.AddSingleton<ITypeChambreRepository>(Store);
            services.AddSingleton<IChambreRepository>(Store);
            services.AddSingleton<INuitChambreRepository>(Store);
            services.AddSingleton<IReservationRepository>(Store);
            services.AddSingleton<IPaiementRepository>(Store);
            services.AddSingleton<IEmailOutboxRepository>(Store);
            services.AddSingleton<IAlerteRepository>(Store);
            services.AddSingleton<IEmailSender>(Store);
        });
    }
}

public class ApiIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task Login_SuccesEtEchec_Retourne200Et401()
    {
        using var factory = new HotelApiFactory();
        var client = factory.CreateClient();

        var okResp = await client.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest(HotelApiFactory.TestAdminEmail, HotelApiFactory.TestAdminPass));

        Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
        var login = await okResp.Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);
        Assert.NotNull(login);
        Assert.Equal("Admin", login!.Role);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));

        var badResp = await client.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest(HotelApiFactory.TestAdminEmail, "MauvaisMotDePasse"));
        Assert.Equal(HttpStatusCode.Unauthorized, badResp.StatusCode);
    }

    [Fact]
    public async Task SansBootstrapAdmin_AucunCompteParDefautNEstCree()
    {
        using var factory = new HotelApiFactory(enableBootstrapAdmin: false);
        var client = factory.CreateClient();

        Assert.Empty(factory.Store.Employes);

        var resp = await client.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest("admin@stayflow.local", "AnyPassword123456!"));
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task PathBaseStayFlow_SertApiHealthEtFallbackSpaSousPrefixe()
    {
        using var factory = new HotelApiFactory(pathBase: "/stayflow");
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        // /stayflow sans slash final redirige vers /stayflow/
        var redirResp = await client.GetAsync("/stayflow");
        Assert.Equal(HttpStatusCode.Redirect, redirResp.StatusCode);
        Assert.Equal("/stayflow/", redirResp.Headers.Location?.OriginalString);

        // Healthcheck sous /stayflow/api/health avec X-Forwarded-Proto: https (sans redirection HTTPS infinie)
        using var healthReq = new HttpRequestMessage(HttpMethod.Get, "/stayflow/api/health");
        healthReq.Headers.Add("X-Forwarded-Proto", "https");
        healthReq.Headers.Add("X-Forwarded-For", "203.0.113.10");
        var healthResp = await client.SendAsync(healthReq);
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        // Endpoint API public sous /stayflow/api/types-chambre
        var typesResp = await client.GetAsync("/stayflow/api/types-chambre");
        Assert.Equal(HttpStatusCode.OK, typesResp.StatusCode);

        // Route API inexistante sous /stayflow/api/inconnu -> 404 JSON ProblemDetails (pas de HTML SPA)
        var missingApi = await client.GetAsync("/stayflow/api/inconnu");
        Assert.Equal(HttpStatusCode.NotFound, missingApi.StatusCode);
        Assert.Equal("application/problem+json", missingApi.Content.Headers.ContentType?.MediaType);

        // Rechargement direct d'une route interne React (/stayflow/chambres, /stayflow/staff/reservations) -> index.html SPA
        var spaRoute = await client.GetAsync("/stayflow/chambres");
        Assert.Equal(HttpStatusCode.OK, spaRoute.StatusCode);
        var html = await spaRoute.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"root\">", html);
        Assert.Contains("/stayflow/assets/", html);
    }

    [Fact]
    public async Task Receptionniste_AccedeAuxLecturesStaffMaisPasAuxEcrituresAdmin()
    {
        using var factory = new HotelApiFactory();
        var client = factory.CreateClient();

        // Admin crée un compte réceptionniste
        var adminLogin = await (await client.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest(HotelApiFactory.TestAdminEmail, HotelApiFactory.TestAdminPass)))
            .Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminLogin!.Token);
        var createEmp = await client.PostAsJsonAsync("/api/gestion/employes",
            new CreerEmployeRequest("Accueil", RoleEmploye.Receptionniste, DateTime.UtcNow.Date, "recep@test.local", "RecepStrongPass123!"));
        Assert.Equal(HttpStatusCode.Created, createEmp.StatusCode);

        // Connexion en tant que réceptionniste
        client.DefaultRequestHeaders.Authorization = null;
        var recepLogin = await (await client.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest("recep@test.local", "RecepStrongPass123!")))
            .Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", recepLogin!.Token);

        // Lecture autorisée pour Réceptionniste
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/gestion/tableau-de-bord")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/gestion/chambres")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/gestion/paiements")).StatusCode);

        // Lecture/écriture Admin refusée (403)
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/gestion/employes")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/gestion/clients")).StatusCode);
    }

    [Fact]
    public async Task EndpointsProteges_SansToken_Retourne401()
    {
        using var factory = new HotelApiFactory();
        var client = factory.CreateClient();

        var resp = await client.GetAsync("/api/reservations");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task ClientToken_SurRouteAdminOuStaff_Retourne403()
    {
        using var factory = new HotelApiFactory();
        var client = factory.CreateClient();

        var regResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nom = "Durand",
            prenom = "Alice",
            email = "alice@test.local",
            motDePasse = "Secret123!",
            telephone = "0600000000",
            pays = "FR"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var auth = await regResp.Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);
        Assert.Equal("Client", auth!.Role);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var adminResp = await client.GetAsync("/api/gestion/employes");
        Assert.Equal(HttpStatusCode.Forbidden, adminResp.StatusCode);

        var staffResp = await client.PostAsync($"/api/reservations/{Guid.NewGuid()}/confirmer", null);
        Assert.Equal(HttpStatusCode.Forbidden, staffResp.StatusCode);
    }

    [Fact]
    public async Task Reserver_PuisDoubleReservation_Retourne201Puis409()
    {
        using var factory = new HotelApiFactory();
        var client = factory.CreateClient();

        var standard = factory.Store.TypesChambre.First(t => t.Nom == "Standard");
        factory.Store.Chambres.RemoveAll(c => c.TypeChambreId == standard.Id && c.Numero != "101");

        var regResp = await client.PostAsJsonAsync("/api/auth/register", new
        {
            nom = "Martin",
            prenom = "Luc",
            email = "luc@test.local",
            motDePasse = "Secret123!",
            telephone = "0611111111",
            pays = "FR"
        });
        var auth = await regResp.Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var arrivee = DateTime.UtcNow.Date.AddDays(10);
        var depart = arrivee.AddDays(2);

        var res1 = await client.PostAsJsonAsync("/api/reservations",
            new ReserverRequest(auth.UtilisateurId, standard.Id, arrivee, depart, 2));
        Assert.Equal(HttpStatusCode.Created, res1.StatusCode);

        var res2 = await client.PostAsJsonAsync("/api/reservations",
            new ReserverRequest(auth.UtilisateurId, standard.Id, arrivee, depart, 2));
        Assert.Equal(HttpStatusCode.Conflict, res2.StatusCode);
    }

    [Fact]
    public async Task SmokeTestComplet_ClientEtStaffEtAdminEtSpaFallback()
    {
        using var factory = new HotelApiFactory();
        var http = factory.CreateClient();

        var spaResp = await http.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, spaResp.StatusCode);
        var spaHtml = await spaResp.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"root\">", spaHtml);

        var adminLogin = await (await http.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest(HotelApiFactory.TestAdminEmail, HotelApiFactory.TestAdminPass))).Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);
        Assert.NotNull(adminLogin);

        var types = await http.GetFromJsonAsync<List<TypeChambreDto>>("/api/types-chambre", JsonOpts);
        Assert.NotNull(types);
        Assert.NotEmpty(types!);

        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);
        var dispos = await http.GetFromJsonAsync<List<HotelReservation.Application.Queries.DisponibiliteTypeDto>>(
            $"/api/disponibilites?arrivee={arrivee:yyyy-MM-dd}&depart={depart:yyyy-MM-dd}&personnes=2", JsonOpts);
        Assert.NotNull(dispos);
        Assert.NotEmpty(dispos!);

        var regResp = await http.PostAsJsonAsync("/api/auth/register", new
        {
            nom = "Smoke",
            prenom = "Client",
            email = "smoke@test.local",
            motDePasse = "Client123!",
            telephone = "0600000000",
            pays = "Maroc"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);

        var clientLogin = await (await http.PostAsJsonAsync("/api/auth/login",
            new AuthLoginRequest("smoke@test.local", "Client123!"))).Content.ReadFromJsonAsync<AuthLoginResponse>(JsonOpts);
        Assert.NotNull(clientLogin);

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", clientLogin!.Token);

        var profil = await http.GetFromJsonAsync<ClientDto>("/api/client/profil", JsonOpts);
        Assert.Equal("smoke@test.local", profil!.Email);
        var putProfil = await http.PutAsJsonAsync("/api/client/profil", new ModifierClientRequest("Smoke", "Client2", "0611", "Maroc"));
        Assert.Equal(HttpStatusCode.NoContent, putProfil.StatusCode);

        var bookResp = await http.PostAsJsonAsync("/api/reservations",
            new ReserverRequest(clientLogin.UtilisateurId, types[0].Id, arrivee, depart, 2));
        Assert.Equal(HttpStatusCode.Created, bookResp.StatusCode);
        var booked = await bookResp.Content.ReadFromJsonAsync<ReservationResultat>(JsonOpts);

        var mesRes = await http.GetFromJsonAsync<List<HotelReservation.Application.Queries.ReservationResumeDto>>("/api/reservations/mes", JsonOpts);
        Assert.Single(mesRes!);

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminLogin!.Token);

        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync($"/api/reservations/{booked!.ReservationId}/confirmer", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync($"/api/reservations/{booked.ReservationId}/paiements",
            new EnregistrerPaiementRequest(booked.MontantTotal, ModePaiement.Carte))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync($"/api/reservations/{booked.ReservationId}/check-in", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync($"/api/reservations/{booked.ReservationId}/check-out", null)).StatusCode);

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", clientLogin.Token);
        var pdfResp = await http.GetAsync($"/api/reservations/{booked.ReservationId}/bon");
        Assert.Equal(HttpStatusCode.OK, pdfResp.StatusCode);
        Assert.Equal("application/pdf", pdfResp.Content.Headers.ContentType?.MediaType);
        var pdfBytes = await pdfResp.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-1.4", System.Text.Encoding.ASCII.GetString(pdfBytes));

        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminLogin.Token);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/gestion/tableau-de-bord")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/gestion/regles")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/gestion/paiements")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/planning")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync($"/api/gestion/clients/{clientLogin.UtilisateurId}/desactiver", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync($"/api/gestion/clients/{clientLogin.UtilisateurId}/activer", null)).StatusCode);
    }
}
