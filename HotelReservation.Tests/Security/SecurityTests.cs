using HotelReservation.Infrastructure.Security;

namespace HotelReservation.Tests.Security;

public class SecurityTests
{
    [Fact]
    public void Pbkdf2PasswordHasher_HashEtVerify_ValideEtRefuseMauvaisMotDePasse()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("MonMotDePasse123!");

        Assert.True(hasher.Verify("MonMotDePasse123!", hash));
        Assert.False(hasher.Verify("AutreMotDePasse", hash));
        Assert.False(hasher.Verify("MonMotDePasse123!", "format-invalide"));
    }

    [Fact]
    public void HmacJetonQrService_GenererEtValider_DetecteFalsification()
    {
        var qr = new HmacJetonQrService("Super-Secret-Key-For-Testing-2026");
        var reservationId = Guid.NewGuid();
        const string reference = "RES-2026-ABC123";

        var jeton = qr.Generer(reservationId, reference);

        Assert.True(qr.Valider(jeton, out var parsedId, out var parsedRef));
        Assert.Equal(reservationId, parsedId);
        Assert.Equal(reference, parsedRef);

        // Falsification de la signature
        var tampered = jeton[..^1] + (jeton[^1] == 'a' ? 'b' : 'a');
        Assert.False(qr.Valider(tampered, out _, out _));
    }
}
