using HotelReservation.Application.Auth;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Tests.Infrastructure;

namespace HotelReservation.Tests.Auth;

public class AuthServiceTests
{
    [Fact]
    public async Task InscrireEtAuthentifierClient_Succes()
    {
        var store = new FakeHotelStore();
        var auth = store.CreerAuthService();

        var inscrit = await auth.InscrireClientAsync(new InscriptionClientRequest(
            "Durand", "Alice", "Alice@Example.com", "Secret123", "0601020304", "FR"));

        Assert.Equal("alice@example.com", inscrit.Email);
        Assert.Equal("Client", inscrit.Role);

        var connecte = await auth.AuthentifierClientAsync(new ConnexionRequest("alice@example.com", "Secret123"));
        Assert.Equal(inscrit.UtilisateurId, connecte.UtilisateurId);
    }

    [Fact]
    public async Task InscrireClient_EmailDejaUtilise_LeveInvalidOperationException()
    {
        var store = new FakeHotelStore();
        var auth = store.CreerAuthService();

        await auth.InscrireClientAsync(new InscriptionClientRequest(
            "Durand", "Alice", "alice@example.com", "Secret123", "06", "FR"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            auth.InscrireClientAsync(new InscriptionClientRequest(
                "Autre", "Bob", "ALICE@example.com", "Secret123", "06", "FR")));
    }

    [Fact]
    public async Task AuthentifierClient_MauvaisMotDePasseOuCompteDesactive_LeveUnauthorizedAccessException()
    {
        var store = new FakeHotelStore();
        var auth = store.CreerAuthService();

        var res = await auth.InscrireClientAsync(new InscriptionClientRequest(
            "Durand", "Alice", "alice@example.com", "Secret123", "06", "FR"));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.AuthentifierClientAsync(new ConnexionRequest("alice@example.com", "Mauvais")));

        store.Clients.Single(c => c.Id == res.UtilisateurId).Desactiver();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            auth.AuthentifierClientAsync(new ConnexionRequest("alice@example.com", "Secret123")));
    }

    [Fact]
    public async Task AuthentifierEmploye_RetourneRoleEmploye()
    {
        var store = new FakeHotelStore();
        var gestionEmployes = store.CreerGestionEmployesService();
        var auth = store.CreerAuthService();

        await gestionEmployes.CreerAsync(
            "Réceptionniste", RoleEmploye.Receptionniste, DateTime.UtcNow.Date, "emp@stayflow.local", "EmpPass123");

        var res = await auth.AuthentifierEmployeAsync(new ConnexionRequest("emp@stayflow.local", "EmpPass123"));

        Assert.Equal("Receptionniste", res.Role);
    }
}
