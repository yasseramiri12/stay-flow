using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Employe : Utilisateur
{
    public string Poste { get; private set; } = string.Empty;
    public RoleEmploye Role { get; private set; }
    public DateTime DateEmbauche { get; private set; }
    
    public ICollection<Reservation> Reservations { get; private set; } = new List<Reservation>();
    
    private Employe() { }
    
    public Employe(string poste, RoleEmploye role, DateTime dateEmbauche, string email, string motDePasseHash)
    {
        Poste = poste;
        Role = role;
        DateEmbauche = dateEmbauche;
        Email = email;
        MotDePasseHash = motDePasseHash;
    }
}