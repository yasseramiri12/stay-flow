namespace HotelReservation.Domain.Entities;

public abstract class Utilisateur
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public string Email { get; protected set; } = string.Empty;
    public string MotDePasseHash { get; protected set; } = string.Empty;
    public bool EstActif { get; protected set; } = true;
}