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

    public void ModifierProfil(string nom, string prenom, string telephone, string pays)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new ArgumentException("Le nom est obligatoire.");
        if (string.IsNullOrWhiteSpace(prenom))
            throw new ArgumentException("Le prénom est obligatoire.");

        Nom = nom;
        Prenom = prenom;
        Telephone = telephone;
        Pays = pays;
    }

    public void AjouterPointsFidelite(int points)
    {
        if (points < 0)
            throw new ArgumentException("Les points ajoutés ne peuvent pas être négatifs.");

        PointsFidelite += points;
    }

    internal static Client Reconstituer(
        Guid id,
        string email,
        string motDePasseHash,
        bool estActif,
        string nom,
        string prenom,
        string telephone,
        string pays,
        int pointsFidelite)
    {
        return new Client
        {
            Id = id,
            Email = email,
            MotDePasseHash = motDePasseHash,
            EstActif = estActif,
            Nom = nom,
            Prenom = prenom,
            Telephone = telephone,
            Pays = pays,
            PointsFidelite = pointsFidelite
        };
    }
}