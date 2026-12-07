using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Notifications;

public class EmailOutboxServiceTests
{
    [Fact]
    public async Task TraiterEnAttenteAsync_EnvoieEtMarqueEnvoye_PuisGereRetries()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "06", "FR");
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        var chambre = new Chambre("101", 1, type.Id);
        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);

        var reservationService = store.CreerReservationService();
        await reservationService.ReserverAsync(new ReserverRequest(
            client.Id, type.Id, DateTime.UtcNow.Date.AddDays(5), DateTime.UtcNow.Date.AddDays(7), 1));

        // 1 email mis en file d'attente à la réservation
        Assert.Single(store.Emails);

        var outboxService = store.CreerEmailOutboxService();

        // 1er essai en échec
        store.SimulerEchecEmail = true;
        var envoyes1 = await outboxService.TraiterEnAttenteAsync();
        Assert.Equal(0, envoyes1);
        Assert.Equal(StatutEnvoi.Echec, store.Emails[0].Statut);
        Assert.Equal(1, store.Emails[0].Tentatives);

        // 2e essai réussi
        store.SimulerEchecEmail = false;
        var envoyes2 = await outboxService.TraiterEnAttenteAsync();
        Assert.Equal(1, envoyes2);
        Assert.Equal(StatutEnvoi.Envoye, store.Emails[0].Statut);
        Assert.NotNull(store.Emails[0].DateEnvoi);
        Assert.Single(store.SentEmails);
    }
}
