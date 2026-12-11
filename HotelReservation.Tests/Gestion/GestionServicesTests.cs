using HotelReservation.Application.Exceptions;
using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Gestion;

public class GestionServicesTests
{
    [Fact]
    public async Task DatabaseSeeder_EstIdempotent_EtNeReinitialisePasUnAdminExistant()
    {
        var store = new FakeHotelStore();
        var seeder1 = store.CreerSeeder(new AdminBootstrapOptions
        {
            Email = "admin@test.local",
            Password = "InitialFakeTestPassword123!"
        });

        await seeder1.SeedAsync();
        var initialHash = store.Employes.Single().MotDePasseHash;

        // Un second démarrage (même avec un autre mot de passe bootstrap) ne doit ni recréer ni réinitialiser l'admin
        var seeder2 = store.CreerSeeder(new AdminBootstrapOptions
        {
            Email = "other@test.local",
            Password = "AnotherFakeTestPassword456!"
        });
        await seeder2.SeedAsync();

        Assert.Single(store.Employes);
        Assert.Equal("admin@test.local", store.Employes[0].Email);
        Assert.Equal(initialHash, store.Employes[0].MotDePasseHash);
        Assert.Equal(3, store.TypesChambre.Count);
        Assert.Equal(6, store.Chambres.Count);
    }

    [Fact]
    public async Task GestionChambres_BloquerEtDebloquerNuit_EmpechePuisAutoriseReservation()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "06", "FR");
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        var chambre = new Chambre("101", 1, type.Id);
        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);

        var gestion = store.CreerGestionChambresService();
        var resService = store.CreerReservationService();

        var nuit = DateTime.UtcNow.Date.AddDays(3);
        await gestion.BloquerNuitAsync(chambre.Id, nuit);

        await Assert.ThrowsAsync<AucuneDisponibiliteException>(() =>
            resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, nuit, nuit.AddDays(1), 1)));

        await gestion.DebloquerNuitAsync(chambre.Id, nuit);

        var res = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, nuit, nuit.AddDays(1), 1));
        Assert.Equal("101", res.NumeroChambre);
    }

    [Fact]
    public async Task ImportExportService_ExportEtImportCsvChambres()
    {
        var store = new FakeHotelStore();
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        store.TypesChambre.Add(type);

        var importExport = store.CreerImportExportService();
        var csvImport = $"Numero;Etage;TypeChambreId\n401;4;{type.Id}\n402;4;{type.Id}";

        var importees = await importExport.ImporterChambresCsvAsync(csvImport);
        Assert.Equal(2, importees);

        var csvExport = await importExport.ExporterChambresCsvAsync();
        Assert.Contains("401;4;", csvExport);
        Assert.Contains("402;4;", csvExport);
    }

    [Fact]
    public async Task BonReservationService_GenerePdfValideAvecJetonQr()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "06", "FR");
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        var chambre = new Chambre("101", 1, type.Id);
        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);

        var resService = store.CreerReservationService();
        var sejourService = store.CreerSejourService();
        var bonService = store.CreerBonReservationService();

        var arrivee = DateTime.UtcNow.Date.AddDays(2);
        var res = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, arrivee, arrivee.AddDays(1), 1));
        var jeton = await sejourService.ConfirmerAsync(res.ReservationId);

        var bon = await bonService.GenererBonAsync(res.ReservationId);

        Assert.Equal(jeton, bon.JetonQr);
        Assert.StartsWith("%PDF-1.4", System.Text.Encoding.ASCII.GetString(bon.PdfBytes));
    }

    [Fact]
    public async Task SejourService_CheckInParQr_ValideEtAssigneEmploye()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "06", "FR");
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        var chambre = new Chambre("101", 1, type.Id);
        var employe = new Employe("Réception", RoleEmploye.Receptionniste, DateTime.UtcNow.Date, "r@test.local", "h");
        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);
        store.Employes.Add(employe);

        var resService = store.CreerReservationService();
        var sejourService = store.CreerSejourService();

        var arrivee = DateTime.UtcNow.Date.AddDays(2);
        var res = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, arrivee, arrivee.AddDays(1), 1));
        var jeton = await sejourService.ConfirmerAsync(res.ReservationId);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sejourService.CheckInParQrAsync("jeton-invalide", employe.Id));

        var checkedInId = await sejourService.CheckInParQrAsync(jeton, employe.Id);

        Assert.Equal(res.ReservationId, checkedInId);
        var reservation = store.Reservations.Single();
        Assert.Equal(StatutReservation.CheckIn, reservation.Statut);
        Assert.Equal(employe.Id, reservation.EmployeId);
        Assert.Equal(StatutChambre.Occupee, chambre.Statut);
    }
}
