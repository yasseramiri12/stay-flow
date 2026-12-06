using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Domain;

public class ReservationTests
{
    private static Reservation CreerReservation(decimal montant = 500m) =>
        new(Guid.NewGuid(), new DateTime(2026, 12, 10), new DateTime(2026, 12, 12), 2, montant);

    [Fact]
    public void Constructeur_Valide_InitialiseEnAttente()
    {
        var reservation = CreerReservation(350m);

        Assert.Equal(StatutReservation.EnAttente, reservation.Statut);
        Assert.Equal(350m, reservation.MontantTotal);
        Assert.False(string.IsNullOrWhiteSpace(reservation.Reference));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Constructeur_DateDepartInvalide_LeveArgumentException(int decalageJours)
    {
        var arrivee = new DateTime(2026, 12, 10);
        var depart = arrivee.AddDays(decalageJours);

        Assert.Throws<ArgumentException>(() =>
            new Reservation(Guid.NewGuid(), arrivee, depart, 2, 200m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructeur_NbPersonnesInvalide_LeveArgumentException(int nbPersonnes)
    {
        Assert.Throws<ArgumentException>(() =>
            new Reservation(Guid.NewGuid(), new DateTime(2026, 12, 10), new DateTime(2026, 12, 12), nbPersonnes, 200m));
    }

    [Fact]
    public void Constructeur_MontantNegatif_LeveArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new Reservation(Guid.NewGuid(), new DateTime(2026, 12, 10), new DateTime(2026, 12, 12), 2, -1m));
    }

    [Fact]
    public void TransitionsValides_EnAttente_Confirmee_CheckIn_Terminee()
    {
        var reservation = CreerReservation();

        reservation.Confirmer();
        Assert.Equal(StatutReservation.Confirmee, reservation.Statut);

        reservation.CheckIn();
        Assert.Equal(StatutReservation.CheckIn, reservation.Statut);

        reservation.CheckOut();
        Assert.Equal(StatutReservation.Terminee, reservation.Statut);
    }

    [Fact]
    public void Annuler_DepuisEnAttenteEtConfirmee_PasseAAnnulee()
    {
        var res1 = CreerReservation();
        res1.Annuler();
        Assert.Equal(StatutReservation.Annulee, res1.Statut);

        var res2 = CreerReservation();
        res2.Confirmer();
        res2.Annuler();
        Assert.Equal(StatutReservation.Annulee, res2.Statut);
    }

    [Fact]
    public void Confirmer_SiNonEnAttente_LeveInvalidOperationException()
    {
        var reservation = CreerReservation();
        reservation.Confirmer();

        Assert.Throws<InvalidOperationException>(() => reservation.Confirmer());
    }

    [Fact]
    public void CheckIn_SiNonConfirmee_LeveInvalidOperationException()
    {
        var reservation = CreerReservation();

        Assert.Throws<InvalidOperationException>(() => reservation.CheckIn());
    }

    [Fact]
    public void CheckOut_SiNonCheckIn_LeveInvalidOperationException()
    {
        var reservation = CreerReservation();
        reservation.Confirmer();

        Assert.Throws<InvalidOperationException>(() => reservation.CheckOut());
    }

    [Fact]
    public void Annuler_SiCheckInOuTerminee_LeveInvalidOperationException()
    {
        var resCheckIn = CreerReservation();
        resCheckIn.Confirmer();
        resCheckIn.CheckIn();
        Assert.Throws<InvalidOperationException>(() => resCheckIn.Annuler());

        var resTerminee = CreerReservation();
        resTerminee.Confirmer();
        resTerminee.CheckIn();
        resTerminee.CheckOut();
        Assert.Throws<InvalidOperationException>(() => resTerminee.Annuler());
    }

    [Fact]
    public void CalculerSolde_CompteUniquementPaiementsValides()
    {
        var reservation = CreerReservation(500m);
        reservation.Paiements.Add(new Paiement(200m, ModePaiement.Carte, StatutPaiement.Valide, DateTime.UtcNow, reservation.Id));
        reservation.Paiements.Add(new Paiement(100m, ModePaiement.Especes, StatutPaiement.EnAttente, DateTime.UtcNow, reservation.Id));
        reservation.Paiements.Add(new Paiement(150m, ModePaiement.Virement, StatutPaiement.Rembourse, DateTime.UtcNow, reservation.Id));

        var solde = reservation.CalculerSolde();

        Assert.Equal(300m, solde);
    }
}
