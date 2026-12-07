using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class RegleTarifaire
{
    public Guid Id { get; private set; }
    public string Nom { get; private set; } = string.Empty;
    public TypeRegle Type { get; private set; }
    public decimal Coefficient { get; private set; }
    public DateTime DateDebut { get; private set; }
    public DateTime DateFin { get; private set; }
    
    public Guid TypeChambreId { get; private set; }
    public TypeChambre TypeChambre { get; private set; } = null!;
    
    private RegleTarifaire() { }
    
    public RegleTarifaire(string nom, TypeRegle type, decimal coefficient, DateTime dateDebut, DateTime dateFin, Guid typeChambreId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new ArgumentException("Le nom de la règle tarifaire est obligatoire.");
        if (coefficient <= 0)
            throw new ArgumentException("Le coefficient doit être supérieur à zéro.");
        if (dateDebut >= dateFin)
            throw new ArgumentException("La date de début doit être antérieure à la date de fin.");

        Id = Guid.NewGuid();
        Nom = nom;
        Type = type;
        Coefficient = coefficient;
        DateDebut = dateDebut;
        DateFin = dateFin;
        TypeChambreId = typeChambreId;
    }
    
    public bool EstApplicable(DateTime date)
    {
        return date.Date >= DateDebut.Date && date.Date <= DateFin.Date;
    }

    public decimal Calculer(decimal prixBase)
    {
        if (prixBase < 0)
            throw new ArgumentException("Le prix de base ne peut pas être négatif.");

        return prixBase * Coefficient;
    }

    public void Modifier(string nom, TypeRegle type, decimal coefficient, DateTime dateDebut, DateTime dateFin)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new ArgumentException("Le nom de la règle tarifaire est obligatoire.");
        if (coefficient <= 0)
            throw new ArgumentException("Le coefficient doit être supérieur à zéro.");
        if (dateDebut >= dateFin)
            throw new ArgumentException("La date de début doit être antérieure à la date de fin.");

        Nom = nom;
        Type = type;
        Coefficient = coefficient;
        DateDebut = dateDebut;
        DateFin = dateFin;
    }

    internal static RegleTarifaire Reconstituer(
        Guid id,
        string nom,
        TypeRegle type,
        decimal coefficient,
        DateTime dateDebut,
        DateTime dateFin,
        Guid typeChambreId)
    {
        return new RegleTarifaire
        {
            Id = id,
            Nom = nom,
            Type = type,
            Coefficient = coefficient,
            DateDebut = dateDebut,
            DateFin = dateFin,
            TypeChambreId = typeChambreId
        };
    }
}