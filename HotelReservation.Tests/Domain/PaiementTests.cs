using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Domain;

public class PaiementTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    public void Constructeur_MontantInvalide_LeveArgumentException(decimal montant)
    {
        Assert.Throws<ArgumentException>(() =>
            new Paiement(montant, ModePaiement.Carte, StatutPaiement.EnAttente, DateTime.UtcNow, Guid.NewGuid()));
    }

    [Fact]
    public void Valider_DepuisEnAttente_PasseAValide()
    {
        var paiement = new Paiement(100m, ModePaiement.Carte, StatutPaiement.EnAttente, DateTime.UtcNow, Guid.NewGuid());

        paiement.Valider();

        Assert.Equal(StatutPaiement.Valide, paiement.Statut);
    }

    [Fact]
    public void Valider_SiNonEnAttente_LeveInvalidOperationException()
    {
        var paiement = new Paiement(100m, ModePaiement.Carte, StatutPaiement.Valide, DateTime.UtcNow, Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => paiement.Valider());
    }

    [Fact]
    public void Rembourser_DepuisValide_PasseARembourse()
    {
        var paiement = new Paiement(100m, ModePaiement.Carte, StatutPaiement.Valide, DateTime.UtcNow, Guid.NewGuid());

        paiement.Rembourser();

        Assert.Equal(StatutPaiement.Rembourse, paiement.Statut);
    }

    [Fact]
    public void Rembourser_SiNonValide_LeveInvalidOperationException()
    {
        var paiement = new Paiement(100m, ModePaiement.Carte, StatutPaiement.EnAttente, DateTime.UtcNow, Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => paiement.Rembourser());
    }
}
