namespace HotelReservation.Domain.Entities;

public class Client : Utilisateur
{
    public string Nom { get; private set; } = string.Empty;
    public string Prenom { get; private set; } = string.Empty;
    public string Telephone { get; private set; } = string.Empty;
    public string Pays { get; private set; } = string.Empty;
    public int PointsFidelite { get; private set; }
    
    public ICollection<Reservation> Reservations { get; private set; } = new List<Reservation>();
    
    private Client() { }
    
    public Client(string nom, string prenom, string email, string motDePasseHash, string telephone, string pays)
    {
        Nom = nom;
        Prenom = prenom;
        Email = email;
        MotDePasseHash = motDePasseHash;
        Telephone = telephone;
        Pays = pays;
    }
}