using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using Microsoft.Extensions.Logging;

namespace HotelReservation.Infrastructure.Data;

public sealed class AdminBootstrapOptions
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Poste { get; set; } = "Directeur";
    public bool SeedDefaultCatalog { get; set; } = true;
}

public sealed class DatabaseSeeder
{
    public const int MinBootstrapPasswordLength = 12;

    private readonly IEmployeRepository _employes;
    private readonly ITypeChambreRepository _typesChambre;
    private readonly IChambreRepository _chambres;
    private readonly IPasswordHasher _hasher;
    private readonly AdminBootstrapOptions _options;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(
        IEmployeRepository employes,
        ITypeChambreRepository typesChambre,
        IChambreRepository chambres,
        IPasswordHasher hasher,
        AdminBootstrapOptions options,
        ILogger<DatabaseSeeder> logger)
    {
        _employes = employes;
        _typesChambre = typesChambre;
        _chambres = chambres;
        _hasher = hasher;
        _options = options;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await ProvisionInitialAdminAsync(ct);

        if (_options.SeedDefaultCatalog)
        {
            await SeedCatalogIfEmptyAsync(ct);
        }
    }

    private async Task ProvisionInitialAdminAsync(CancellationToken ct)
    {
        var allEmployees = await _employes.ListerTousAsync(ct);
        if (allEmployees.Any(e => e.Role == RoleEmploye.Admin))
        {
            _logger.LogDebug("Un compte administrateur existe déjà ; provisionnement initial ignoré.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_options.Email) || string.IsNullOrWhiteSpace(_options.Password))
        {
            _logger.LogWarning(
                "Aucun administrateur existant en base. Définissez BootstrapAdmin__Email et BootstrapAdmin__Password pour provisionner le premier administrateur.");
            return;
        }

        if (_options.Password.Length < MinBootstrapPasswordLength)
        {
            throw new InvalidOperationException(
                $"BootstrapAdmin:Password doit contenir au moins {MinBootstrapPasswordLength} caractères.");
        }

        var email = _options.Email.Trim().ToLowerInvariant();
        if (await _employes.ObtenirParEmailAsync(email, ct) is not null)
        {
            _logger.LogWarning(
                "Un compte existe déjà pour l'adresse {Email} ; aucune réinitialisation automatique n'est effectuée.",
                email);
            return;
        }

        var poste = string.IsNullOrWhiteSpace(_options.Poste) ? "Directeur" : _options.Poste.Trim();
        var admin = new Employe(
            poste,
            RoleEmploye.Admin,
            DateTime.UtcNow.Date,
            email,
            _hasher.Hash(_options.Password));

        await _employes.AjouterAsync(admin, ct);
        _logger.LogInformation("Compte administrateur initial provisionné pour {Email}.", email);
    }

    private async Task SeedCatalogIfEmptyAsync(CancellationToken ct)
    {
        var existingTypes = await _typesChambre.ListerAvecReglesEtImagesAsync(ct);
        if (existingTypes.Count > 0)
        {
            return;
        }

        var standard = new TypeChambre("Standard", "Chambre confortable pour 2 personnes", 2, 100m, "WiFi, TV, Climatisation");
        var superieure = new TypeChambre("Supérieure", "Chambre spacieuse avec vue jardin", 3, 150m, "WiFi, TV, Minibar, Balcon");
        var suite = new TypeChambre("Suite", "Suite luxueuse avec salon séparé", 4, 260m, "WiFi, TV 4K, Jacuzzi, Balcon, Petit-déjeuner");

        await _typesChambre.AjouterAsync(standard, ct);
        await _typesChambre.AjouterAsync(superieure, ct);
        await _typesChambre.AjouterAsync(suite, ct);

        var debut = new DateTime(DateTime.UtcNow.Year, 1, 1);
        var fin = new DateTime(DateTime.UtcNow.Year + 2, 12, 31);
        await _typesChambre.AjouterRegleAsync(
            new RegleTarifaire("Majoration Week-end", TypeRegle.WeekEnd, 1.15m, debut, fin, standard.Id), ct);
        await _typesChambre.AjouterRegleAsync(
            new RegleTarifaire("Majoration Week-end", TypeRegle.WeekEnd, 1.15m, debut, fin, superieure.Id), ct);
        await _typesChambre.AjouterRegleAsync(
            new RegleTarifaire("Fidélité Suite", TypeRegle.Fidelite, 0.90m, debut, fin, suite.Id), ct);

        var chambres = new[]
        {
            new Chambre("101", 1, standard.Id),
            new Chambre("102", 1, standard.Id),
            new Chambre("103", 1, standard.Id),
            new Chambre("201", 2, superieure.Id),
            new Chambre("202", 2, superieure.Id),
            new Chambre("301", 3, suite.Id)
        };

        foreach (var c in chambres)
        {
            await _chambres.AjouterAsync(c, ct);
        }

        _logger.LogInformation("Catalogue hôtelier initial (types de chambres, règles et chambres) initialisé.");
    }
}
