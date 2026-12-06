using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Domain;

public class ChambreTests
{
    private static Chambre CreerChambre() => new("101", 1, Guid.NewGuid());

    [Fact]
    public void CycleComplet_Disponible_Occupee_Nettoyage_Disponible()
    {
        var chambre = CreerChambre();
        Assert.Equal(StatutChambre.Disponible, chambre.Statut);

        chambre.MarquerOccupee();
        Assert.Equal(StatutChambre.Occupee, chambre.Statut);

        chambre.MarquerANettoyer();
        Assert.Equal(StatutChambre.Nettoyage, chambre.Statut);

        chambre.MarquerDisponible();
        Assert.Equal(StatutChambre.Disponible, chambre.Statut);
    }

    [Fact]
    public void MettreHorsService_DepuisDisponible_PuisMarquerDisponible()
    {
        var chambre = CreerChambre();

        chambre.MettreHorsService();
        Assert.Equal(StatutChambre.HorsService, chambre.Statut);

        chambre.MarquerDisponible();
        Assert.Equal(StatutChambre.Disponible, chambre.Statut);
    }

    [Fact]
    public void TransitionsInvalides_LeventInvalidOperationException()
    {
        var chambre = CreerChambre();

        Assert.Throws<InvalidOperationException>(() => chambre.MarquerANettoyer());
        Assert.Throws<InvalidOperationException>(() => chambre.MarquerDisponible());

        chambre.MarquerOccupee();
        Assert.Throws<InvalidOperationException>(() => chambre.MarquerOccupee());
        Assert.Throws<InvalidOperationException>(() => chambre.MettreHorsService());
    }
}
