namespace HotelReservation.Domain.Entities;

public class TypeChambre
{
    public Guid Id { get; private set; }
    public string Nom { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int Capacite { get; private set; } 
    public decimal PrixBase { get; private set; }
    public string Equipements { get; private set; } = string.Empty;
    
    public ICollection<Chambre> Chambres { get; private set; } = new List<Chambre>();
    public ICollection<ImageChambre> Images { get; private set; } = new List<ImageChambre>();
    public ICollection<RegleTarifaire> ReglesTarifaires { get; private set; } = new List<RegleTarifaire>();
    
    private TypeChambre() { }

    public TypeChambre(string nom, string description, int capacite, decimal prixBase, string equipements)
    {
        if (capacite <= 0 )
            throw new ArgumentException("La capacité d'une chambre doit être supérieure à zéro.");
        if (prixBase < 0)
            throw new ArgumentException("Le prix de base d'une chambre ne peut pas être négatif.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new ArgumentException("Le nom du type de chambre est obligatoire.");
        
        Id = Guid.NewGuid();
        Nom = nom;
        Description = description;
        Capacite = capacite;
        Equipements = equipements;
        PrixBase = prixBase;
    }
    
    public void ModifierPrixBase(decimal nouveauPrix)
    {
        if (nouveauPrix < 0)
            throw new ArgumentException("Le prix de base ne peut pas être négatif.");

        PrixBase = nouveauPrix;
    }

    public void Modifier(string nom, string description, int capacite, decimal prixBase, string equipements)
    {
        if (capacite <= 0)
            throw new ArgumentException("La capacité d'une chambre doit être supérieure à zéro.");
        if (prixBase < 0)
            throw new ArgumentException("Le prix de base d'une chambre ne peut pas être négatif.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new ArgumentException("Le nom du type de chambre est obligatoire.");

        Nom = nom;
        Description = description;
        Capacite = capacite;
        PrixBase = prixBase;
        Equipements = equipements;
    }

    internal static TypeChambre Reconstituer(
        Guid id,
        string nom,
        string description,
        int capacite,
        decimal prixBase,
        string equipements,
        IEnumerable<RegleTarifaire>? regles = null,
        IEnumerable<ImageChambre>? images = null)
    {
        var type = new TypeChambre
        {
            Id = id,
            Nom = nom,
            Description = description,
            Capacite = capacite,
            PrixBase = prixBase,
            Equipements = equipements
        };

        if (regles is not null)
        {
            foreach (var regle in regles)
            {
                type.ReglesTarifaires.Add(regle);
            }
        }

        if (images is not null)
        {
            foreach (var image in images)
            {
                type.Images.Add(image);
            }
        }

        return type;
    }
}