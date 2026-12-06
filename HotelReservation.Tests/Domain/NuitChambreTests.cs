using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Domain;

public class NuitChambreTests
{
    private static NuitChambre CreerNuit(decimal prix = 100m) =>
        new(new DateTime(2026, 12, 10), prix, Guid.NewGuid());

    [Fact]
    public void Reserver_DepuisLibre_PasseAReservee()
    {
        var nuit = CreerNuit();
        var reservationId = Guid.NewGuid();

        nuit.Reserver(reservationId, 120m);

        Assert.Equal(EtatNuit.Reservee, nuit.Etat);
        Assert.Equal(reservationId, nuit.ReservationId);
        Assert.Equal(120m, nuit.PrixApplique);
    }

    [Fact]
    public void Reserver_SiNonLibre_LeveInvalidOperationException()
    {
        var nuit = CreerNuit();
        nuit.Reserver(Guid.NewGuid(), 120m);

        Assert.Throws<InvalidOperationException>(() => nuit.Reserver(Guid.NewGuid(), 120m));
    }

    [Fact]
    public void Liberer_DepuisReservee_PasseALibre()
    {
        var nuit = CreerNuit();
        nuit.Reserver(Guid.NewGuid(), 120m);

        nuit.Liberer();

        Assert.Equal(EtatNuit.Libre, nuit.Etat);
        Assert.Null(nuit.ReservationId);
    }

    [Fact]
    public void Liberer_SiBloquee_LeveInvalidOperationException()
    {
        var nuit = CreerNuit();
        nuit.Bloquer();

        Assert.Throws<InvalidOperationException>(() => nuit.Liberer());
    }

    [Fact]
    public void Bloquer_Et_Debloquer_TransitionsValides()
    {
        var nuit = CreerNuit();

        nuit.Bloquer();
        Assert.Equal(EtatNuit.Bloquee, nuit.Etat);

        nuit.Debloquer();
        Assert.Equal(EtatNuit.Libre, nuit.Etat);
    }

    [Fact]
    public void Bloquer_SiNonLibre_LeveInvalidOperationException()
    {
        var nuit = CreerNuit();
        nuit.Reserver(Guid.NewGuid(), 100m);

        Assert.Throws<InvalidOperationException>(() => nuit.Bloquer());
    }

    [Fact]
    public void Debloquer_SiNonBloquee_LeveInvalidOperationException()
    {
        var nuit = CreerNuit();

        Assert.Throws<InvalidOperationException>(() => nuit.Debloquer());
    }
}
