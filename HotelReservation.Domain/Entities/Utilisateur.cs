namespace HotelReservation.Domain.Entities;

public abstract class Utilisateur
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string MotDePasseHash { get; set; } = string.Empty;
    public bool EstActif { get; set; } = true;
}