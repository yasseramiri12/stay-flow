using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Reservations;

public class SejourEtPaiementServiceTests
{
    private static async Task<(FakeHotelStore Store, ReservationResultat Resultat, Chambre Chambre)> CreerReservationAsync()
    {
        var store = new FakeHotelStore();
        var client = new Client("Martin", "Claire", "claire@example.com", "hash", "0611111111", "FR");
        var type = new TypeChambre("Standard", "Chambre standard", 2, 100m, "WiFi");
        var chambre = new Chambre("202", 2, type.Id);

        store.Clients.Add(client);
        store.TypesChambre.Add(type);
        store.Chambres.Add(chambre);

        var reservationService = store.CreerReservationService();
        var arrivee = DateTime.UtcNow.Date.AddDays(5);
        var depart = arrivee.AddDays(2);

        var resultat = await reservationService.ReserverAsync(
            new ReserverRequest(client.Id, type.Id, arrivee, depart, 2));

        return (store, resultat, chambre);
    }

    [Fact]
    public async Task FluxComplet_Confirmer_CheckIn_Paiement_CheckOut()
    {
        var (store, resultat, chambre) = await CreerReservationAsync();

        var sejourService = store.CreerSejourService();
        var paiementService = store.CreerPaiementService();

        await sejourService.ConfirmerAsync(resultat.ReservationId);
        await sejourService.CheckInAsync(resultat.ReservationId);

        Assert.Equal(StatutChambre.Occupee, chambre.Statut);

        // Check-out bloqué tant que le solde > 0
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sejourService.CheckOutAsync(resultat.ReservationId));

        // Paiement total
        var soldeRestant = await paiementService.EnregistrerAsync(
            resultat.ReservationId, resultat.MontantTotal, ModePaiement.Carte);

        Assert.Equal(0m, soldeRestant);

        await sejourService.CheckOutAsync(resultat.ReservationId);

        var reservation = store.Reservations.First(r => r.Id == resultat.ReservationId);
        Assert.Equal(StatutReservation.Terminee, reservation.Statut);
        Assert.Equal(StatutChambre.Nettoyage, chambre.Statut);
    }

    [Fact]
    public async Task EnregistrerAsync_MontantSuperieurAuSolde_Refuse()
    {
        var (store, resultat, _) = await CreerReservationAsync();

        var paiementService = store.CreerPaiementService();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            paiementService.EnregistrerAsync(resultat.ReservationId, resultat.MontantTotal + 1m, ModePaiement.Carte));
    }

    [Fact]
    public async Task AnnulerAsync_LibereLesNuits_EtPermetNouvelleReservation()
    {
        var (store, resultat, _) = await CreerReservationAsync();

        var sejourService = store.CreerSejourService();
        await sejourService.AnnulerAsync(resultat.ReservationId);

        var reservation = store.Reservations.First(r => r.Id == resultat.ReservationId);
        Assert.Equal(StatutReservation.Annulee, reservation.Statut);
        Assert.All(store.NuitsChambre, n =>
        {
            Assert.Equal(EtatNuit.Libre, n.Etat);
            Assert.Null(n.ReservationId);
        });

        // Vérifie que les nuits libérées peuvent être ré-attribuées
        var reservationService = store.CreerReservationService();
        var arrivee = reservation.DateArrivee;
        var depart = reservation.DateDepart;
        var nouvelle = await reservationService.ReserverAsync(
            new ReserverRequest(reservation.ClientId, store.TypesChambre[0].Id, arrivee, depart, 2));

        Assert.NotEqual(resultat.ReservationId, nouvelle.ReservationId);
        Assert.Equal(2, store.NuitsChambre.Count(n => n.ReservationId == nouvelle.ReservationId && n.Etat == EtatNuit.Reservee));
    }

    [Fact]
    public async Task RembourserAsync_PassePaiementARembourse()
    {
        var (store, resultat, _) = await CreerReservationAsync();
        var paiementService = store.CreerPaiementService();

        await paiementService.EnregistrerAsync(resultat.ReservationId, 100m, ModePaiement.Carte);
        var paiementId = store.Paiements.Single().Id;

        await paiementService.RembourserAsync(paiementId);

        Assert.Equal(StatutPaiement.Rembourse, store.Paiements.Single().Statut);
    }
}
