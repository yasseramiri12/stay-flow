using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Domain;

public class EmailOutboxTests
{
    private static EmailOutbox CreerEmail() =>
        new("client@example.com", "Confirmation", "Votre réservation est confirmée.", Guid.NewGuid());

    [Fact]
    public void MarquerEnvoye_DepuisEnAttente_PasseAEnvoyeEtDefinitDateEnvoi()
    {
        var email = CreerEmail();

        email.MarquerEnvoye();

        Assert.Equal(StatutEnvoi.Envoye, email.Statut);
        Assert.NotNull(email.DateEnvoi);
    }

    [Fact]
    public void MarquerEnvoye_SiNonEnAttente_LeveInvalidOperationException()
    {
        var email = CreerEmail();
        email.MarquerEnvoye();

        Assert.Throws<InvalidOperationException>(() => email.MarquerEnvoye());
    }

    [Fact]
    public void MarquerEchec_IncrementeTentativesEtGardeDateEnvoiNull()
    {
        var email = CreerEmail();

        email.MarquerEchec();

        Assert.Equal(StatutEnvoi.Echec, email.Statut);
        Assert.Equal(1, email.Tentatives);
        Assert.Null(email.DateEnvoi);
    }

    [Fact]
    public void MarquerEchec_SiDejaEnvoye_LeveInvalidOperationException()
    {
        var email = CreerEmail();
        email.MarquerEnvoye();

        Assert.Throws<InvalidOperationException>(() => email.MarquerEchec());
    }

    [Fact]
    public void Reessayer_Max3Tentatives_LeveInvalidOperationExceptionApres3Echecs()
    {
        var email = CreerEmail();

        // Tentative 1
        email.MarquerEchec();
        email.Reessayer();
        Assert.Equal(StatutEnvoi.EnAttente, email.Statut);

        // Tentative 2
        email.MarquerEchec();
        email.Reessayer();
        Assert.Equal(StatutEnvoi.EnAttente, email.Statut);

        // Tentative 3 -> Tentatives == 3
        email.MarquerEchec();
        Assert.Equal(3, email.Tentatives);
        Assert.Throws<InvalidOperationException>(() => email.Reessayer());
    }

    [Fact]
    public void Reessayer_SiNonEchec_LeveInvalidOperationException()
    {
        var email = CreerEmail();

        Assert.Throws<InvalidOperationException>(() => email.Reessayer());
    }
}
