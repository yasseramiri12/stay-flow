using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Chambre
{
    public Guid Id { get; private set; }
    public string Numero { get; private set; } = string.Empty;
    public int Etage { get; private set; }
    public StatutChambre Statut { get; private set; } = StatutChambre.Disponible;

    public Guid TypeChambreId { get; private set; }
    public TypeChambre TypeChambre { get; private set; } = null!;
    
    public ICollection<NuitChambre> NuitsChambre { get; private set; } = new List<NuitChambre>();
    private Chambre() { }
    
    public Chambre(string numero, int etage, Guid typeChambreId)
    {
        if (etage < 0)
            throw new ArgumentException("L'étage ne peut pas être négatif.");
        if (string.IsNullOrWhiteSpace(numero))
            throw new ArgumentException("Le numéro de la chambre est obligatoire.");
        Id = Guid.NewGuid();
        Numero = numero;
        Etage = etage;
        TypeChambreId = typeChambreId;
    }
    
    public void MarquerOccupee()
    {
        if (Statut != StatutChambre.Disponible)
            throw new InvalidOperationException(
                $"Impossible de marquer une chambre comme occupée si elle n'est pas disponible. Statut actuel : {Statut}.");

        Statut = StatutChambre.Occupee;
    }
    
    public void MarquerANettoyer()
    {
        if (Statut != StatutChambre.Occupee)
            throw new InvalidOperationException(
                $"Impossible de marquer une chambre comme à nettoyer si elle n'est pas occupée. Statut actuel : {Statut}.");

        Statut = StatutChambre.Nettoyage;
    }
    
    public void MarquerDisponible()
    {
        if (Statut is not (StatutChambre.Nettoyage or StatutChambre.HorsService))
            throw new InvalidOperationException(
                $"Impossible de marquer une chambre comme disponible si elle n'est pas en nettoyage. Statut actuel : {Statut}.");

        Statut = StatutChambre.Disponible;
    }
    
    public void MettreHorsService()
    {
        if (Statut is StatutChambre.Occupee)
            throw new InvalidOperationException(
                $"Impossible de mettre une chambre hors service si elle est occupée. Statut actuel : {Statut}.");

        Statut = StatutChambre.HorsService;
    }

    public void Modifier(string numero, int etage, Guid typeChambreId)
    {
        if (etage < 0)
            throw new ArgumentException("L'étage de la chambre doit être supérieur ou égal à zéro.");
        if (string.IsNullOrWhiteSpace(numero))
            throw new ArgumentException("Le numéro de la chambre est obligatoire.");

        Numero = numero;
        Etage = etage;
        TypeChambreId = typeChambreId;
    }

    internal static Chambre Reconstituer(
        Guid id,
        string numero,
        int etage,
        StatutChambre statut,
        Guid typeChambreId)
    {
        return new Chambre
        {
            Id = id,
            Numero = numero,
            Etage = etage,
            Statut = statut,
            TypeChambreId = typeChambreId
        };
    }
}