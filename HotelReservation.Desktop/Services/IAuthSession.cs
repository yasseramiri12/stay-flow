using HotelReservation.Desktop.Models;

namespace HotelReservation.Desktop.Services;

public interface IAuthSession
{
    string? Token { get; }
    string? Role { get; }
    Guid UtilisateurId { get; }
    string? Email { get; }
    string? NomComplet { get; }
    bool IsAuthenticated { get; }
    void Set(LoginResponse response);
    void Clear();
}

public sealed class AuthSession : IAuthSession
{
    public string? Token { get; private set; }
    public string? Role { get; private set; }
    public Guid UtilisateurId { get; private set; }
    public string? Email { get; private set; }
    public string? NomComplet { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);

    public void Set(LoginResponse response)
    {
        Token = response.Token;
        Role = response.Role;
        UtilisateurId = response.UtilisateurId;
        Email = response.Email;
        NomComplet = response.NomComplet;
    }

    public void Clear()
    {
        Token = null;
        Role = null;
        UtilisateurId = Guid.Empty;
        Email = null;
        NomComplet = null;
    }
}
