using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Alertes;

public class AlerteServiceTests
{
    [Fact]
    public async Task GenererAlertesAsync_DetecteArriveeDemain_ImpayeEnRetard_ChambreANettoyer_EtEviteDoublons()
    {
        var store = new FakeHotelStore();
        var client = new Client("Dupont", "Jean", "jean@example.com", "hash", "06", "FR");
        var type = new TypeChambre("Standard", "Desc", 2, 100m, "WiFi");
        var ch1 = new Chambre("101", 1, type.Id);
        var ch2 = new Chambre("102", 1, type.Id);
        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(ch1);
        store.Chambres.Add(ch2);

        var resService = store.CreerReservationService();
        var sejourService = store.CreerSejourService();
        var paiementService = store.CreerPaiementService();
        var alerteService = store.CreerAlerteService();

        var aujourdHui = DateTime.UtcNow.Date;
        var demain = aujourdHui.AddDays(1);

        // Réservation 1 : arrivée demain, confirmée, pas encore payée
        var r1 = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, demain, demain.AddDays(2), 1));
        await sejourService.ConfirmerAsync(r1.ReservationId);

        // Réservation 2 : arrivée aujourd'hui -> check-in + paiement + check-out => chambre ch2 en Nettoyage
        var r2 = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, aujourdHui, aujourdHui.AddDays(1), 1));
        await sejourService.ConfirmerAsync(r2.ReservationId);
        await sejourService.CheckInAsync(r2.ReservationId);
        await paiementService.EnregistrerAsync(r2.ReservationId, r2.MontantTotal, ModePaiement.Carte);
        await sejourService.CheckOutAsync(r2.ReservationId);

        // Réservation 3 : arrivée aujourd'hui, impayée (simule retard de paiement)
        var r3 = await resService.ReserverAsync(new ReserverRequest(client.Id, type.Id, aujourdHui, aujourdHui.AddDays(1), 1));
        // Aucune chambre ch3 -> r3 prend ch1 car aujourd'hui < demain (r1 commence demain)

        var creees = await alerteService.GenererAlertesAsync(aujourdHui);

        Assert.Equal(3, creees);
        Assert.Contains(store.Alertes, a => a.Type == TypeAlerte.ArriveeDemain && a.ReservationId == r1.ReservationId);
        Assert.Contains(store.Alertes, a => a.Type == TypeAlerte.ChambreANettoyer && a.ReservationId == r2.ReservationId);
        Assert.Contains(store.Alertes, a => a.Type == TypeAlerte.ImpayeEnRetard && a.ReservationId == r3.ReservationId);

        // 2e exécution sans lecture -> 0 doublon
        var doublons = await alerteService.GenererAlertesAsync(aujourdHui);
        Assert.Equal(0, doublons);

        // Marquer comme lue
        var premiere = store.Alertes[0];
        await alerteService.MarquerCommeLueAsync(premiere.Id);
        Assert.True(premiere.EstLue);
    }
}
