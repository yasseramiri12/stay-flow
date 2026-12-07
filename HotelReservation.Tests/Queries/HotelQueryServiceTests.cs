using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Queries;

public class HotelQueryServiceTests
{
    [Fact]
    public async Task RechercherDisponibilites_Et_TableauDeBord_RetournentDonneesExactes()
    {
        var store = new FakeHotelStore();
        var seeder = store.CreerSeeder();
        await seeder.SeedAsync();

        var client = new Client("Client", "Test", "c@test.local", "hash", "06", "FR");
        store.Clients.Add(client);

        var query = store.CreerHotelQueryService();
        var resService = store.CreerReservationService();
        var sejourService = store.CreerSejourService();
        var paiementService = store.CreerPaiementService();

        var aujourdHui = DateTime.UtcNow.Date;
        var dispos = await query.RechercherDisponibilitesAsync(aujourdHui, aujourdHui.AddDays(2), 3);

        // Standard (capacité 2) est exclue pour 3 personnes ; Supérieure (3) et Suite (4) restent
        Assert.Equal(2, dispos.Count);

        var standard = store.TypesChambre.First(t => t.Nom == "Standard");
        var res = await resService.ReserverAsync(new ReserverRequest(client.Id, standard.Id, aujourdHui, aujourdHui.AddDays(2), 2));
        await sejourService.ConfirmerAsync(res.ReservationId);
        await sejourService.CheckInAsync(res.ReservationId);
        await paiementService.EnregistrerAsync(res.ReservationId, res.MontantTotal, ModePaiement.Carte);

        var mesReservations = await query.ObtenirReservationsClientAsync(client.Id);
        Assert.Single(mesReservations);
        Assert.Equal(0m, mesReservations[0].SoldeRestant);

        var dashboard = await query.ObtenirTableauDeBordAsync(aujourdHui);
        Assert.Equal(6, dashboard.ChambresTotales);
        Assert.Equal(1, dashboard.ChambresOccupees);
        Assert.Equal(5, dashboard.ChambresDisponibles);
        Assert.Equal(res.MontantTotal, dashboard.ChiffreAffairesValide);
        Assert.Equal(1, dashboard.ArriveesAujourdhui);
    }
}
