namespace HotelReservation.Application.Abstractions;

public interface IPasswordHasher
{
    string Hash(string motDePasse);
    bool Verify(string motDePasse, string hash);
}

public interface IJetonQrService
{
    string Generer(Guid reservationId, string reference);
    bool Valider(string jeton, out Guid reservationId, out string reference);
}

public interface IEmailSender
{
    Task EnvoyerAsync(string destinataire, string sujet, string corps, CancellationToken ct = default);
}
