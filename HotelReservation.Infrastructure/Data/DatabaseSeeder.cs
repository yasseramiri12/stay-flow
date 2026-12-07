using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Infrastructure.Data;

public sealed class DatabaseSeeder
{
    private readonly IEmployeRepository _employes;
    private readonly ITypeChambreRepository _typesChambre;
    private readonly IChambreRepository _chambres;
    private readonly IPasswordHasher _hasher;

    public DatabaseSeeder(
        IEmployeRepository employes,
        ITypeChambreRepository typesChambre,
        IChambreRepository chambres,
        IPasswordHasher hasher)
    {
        _employes = employes;
        _typesChambre = typesChambre;
        _chambres = chambres;
        _hasher = hasher;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await _employes.ObtenirParEmailAsync("admin@stayflow.local", ct) is null)
        {
            var admin = new Employe(
                "Directeur",
                RoleEmploye.Admin,
                DateTime.UtcNow.Date,
                "admin@stayflow.local",
                _hasher.Hash("Admin123!"));
            await _employes.AjouterAsync(admin, ct);
        }

        if (await _employes.ObtenirParEmailAsync("reception@stayflow.local", ct) is null)
        {
            var reception = new Employe(
                "Réceptionniste",
                RoleEmploye.Receptionniste,
                DateTime.UtcNow.Date,
                "reception@stayflow.local",
                _hasher.Hash("Reception123!"));
            await _employes.AjouterAsync(reception, ct);
        }

        var existingTypes = await _typesChambre.ListerAvecReglesEtImagesAsync(ct);
        if (existingTypes.Count == 0)
        {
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
        }
    }
}
