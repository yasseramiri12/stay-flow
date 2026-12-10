namespace HotelReservation.Desktop.Models;

public sealed record LoginRequest(string Email, string MotDePasse);
public sealed record LoginResponse(string Token, string Role, DateTime ExpireLeUtc, Guid UtilisateurId, string Email, string NomComplet);
