using HotelReservation.Application.Exceptions;
using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Reservations;

public class ReservationServiceTests
{
    private static (FakeHotelStore Store, Client Client, TypeChambre Type, Chambre Chambre) SeedBase()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "0600000000", "FR");
        var type = new TypeChambre("Double", "Chambre double", 2, 100m, "WiFi");
        var chambre = new Chambre("101", 1, type.Id);

        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);

        return (store, client, type, chambre);
    }

    [Fact]
    public async Task ReserverAsync_Succes_CreeReservationEtNuits()
    {
        var (store, client, type, _) = SeedBase();
        var service = store.CreerReservationService();

        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);

        var resultat = await service.ReserverAsync(new ReserverRequest(
            client.Id, type.Id, arrivee, depart, 2));

        Assert.NotEqual(Guid.Empty, resultat.ReservationId);
        Assert.Equal("101", resultat.NumeroChambre);
        Assert.Equal(200m, resultat.MontantTotal);
        Assert.Single(store.Reservations);
        Assert.Equal(2, store.NuitsChambre.Count(n => n.ReservationId == resultat.ReservationId && n.Etat == EtatNuit.Reservee));
    }

    [Fact]
    public async Task ReserverAsync_CapaciteDepassee_LeveCapaciteDepasseeException()
    {
        var (store, client, type, _) = SeedBase();
        var service = store.CreerReservationService();

        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);

        await Assert.ThrowsAsync<CapaciteDepasseeException>(() =>
            service.ReserverAsync(new ReserverRequest(client.Id, type.Id, arrivee, depart, 3)));
    }

    [Fact]
    public async Task ReserverAsync_ClientIntrouvable_LeveClientIntrouvableException()
    {
        var (store, _, type, _) = SeedBase();
        var service = store.CreerReservationService();

        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);

        await Assert.ThrowsAsync<ClientIntrouvableException>(() =>
            service.ReserverAsync(new ReserverRequest(Guid.NewGuid(), type.Id, arrivee, depart, 2)));
    }

    [Fact]
    public async Task ReserverAsync_AucuneDisponibilite_LeveAucuneDisponibiliteException()
    {
        var (store, client, type, _) = SeedBase();
        var service = store.CreerReservationService();

        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);

        await service.ReserverAsync(new ReserverRequest(client.Id, type.Id, arrivee, depart, 2));

        await Assert.ThrowsAsync<AucuneDisponibiliteException>(() =>
            service.ReserverAsync(new ReserverRequest(client.Id, type.Id, arrivee, depart, 2)));
    }
}
