using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Reservation
{
    public Guid Id { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public DateTime DateArrivee { get; private set; }
    public DateTime DateDepart { get; private set; }
    public int NbPersonnes { get; private set; }
    public StatutReservation Statut { get; private set; } = StatutReservation.EnAttente;
    public decimal MontantTotal { get; private set; }
    public string JetonQr { get; private set; } = string.Empty;

    public Guid ClientId { get; private set; }
    public Client Client { get; private set; } = null!;

    public Guid? EmployeId { get; private set; }
    public Employe? Employe { get; private set; }
    
    public ICollection<Paiement> Paiements { get; private set; } = new List<Paiement>();
    
    public ICollection<NuitChambre> NuitsChambres { get; private set; } = new List<NuitChambre>();
    
    private Reservation() { }
    
    public Reservation(Guid clientId, DateTime dateArrivee, DateTime dateDepart, int nbPersonnes, decimal montantTotal)
    {
        var arrivee = dateArrivee.Date;
        var depart = dateDepart.Date;

        if (depart <= arrivee)
            throw new ArgumentException("La date de départ doit être après la date d'arrivée.");
        if (nbPersonnes <= 0)
            throw new ArgumentException("Le nombre de personnes doit être supérieur à zéro.");
        if (montantTotal < 0)
            throw new ArgumentException("Le montant total ne peut pas être négatif.");

        Id = Guid.NewGuid();
        Reference = GenerateReference();
        ClientId = clientId;
        DateArrivee = arrivee;
        DateDepart = depart;
        NbPersonnes = nbPersonnes;
        MontantTotal = montantTotal;
    }
    
    public void Confirmer()
    {
        if (Statut != StatutReservation.EnAttente)
            throw new InvalidOperationException(
                $"Impossible de confirmer une réservation au statut {Statut}.");

        Statut = StatutReservation.Confirmee;
    }

    public void Annuler()
    {
        if (Statut is StatutReservation.CheckIn or StatutReservation.Terminee)
        {
            throw new InvalidOperationException(
                $"Impossible d'annuler une réservation au statut {Statut}.");
        }

        foreach (var nuit in NuitsChambres)
        {
            nuit.Liberer();
        }

        Statut = StatutReservation.Annulee;
    }
    
    public void CheckIn()
    {
        if (Statut != StatutReservation.Confirmee)
            throw new InvalidOperationException(
                $"Impossible de faire le check-in d'une réservation au statut {Statut}.");

        Statut = StatutReservation.CheckIn;
    }
    
    public void CheckOut()
    {
        if (Statut != StatutReservation.CheckIn)
            throw new InvalidOperationException(
                $"Impossible de faire le check-out d'une réservation au statut {Statut}.");

        Statut = StatutReservation.Terminee;
    }

    public void AssignerEmploye(Guid employeId)
    {
        EmployeId = employeId;
    }

    public void DefinirJetonQr(string jeton)
    {
        if (string.IsNullOrWhiteSpace(jeton))
            throw new ArgumentException("Le jeton QR est obligatoire.");

        JetonQr = jeton;
    }

    public decimal CalculerSolde()
    {
        decimal totalPaye = 0;

        foreach (var paiement in Paiements)
        {
            if (paiement.Statut == StatutPaiement.Valide)
            {
                totalPaye += paiement.Montant;
            }
        }
        return MontantTotal - totalPaye;
    }
    
    private static string GenerateReference()
    {
        return $"RES-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..6].ToUpper()}";
    }

    internal static Reservation Reconstituer(
        Guid id,
        string reference,
        DateTime dateArrivee,
        DateTime dateDepart,
        int nbPersonnes,
        StatutReservation statut,
        decimal montantTotal,
        string jetonQr,
        Guid clientId,
        Guid? employeId,
        IEnumerable<NuitChambre>? nuits = null,
        IEnumerable<Paiement>? paiements = null)
    {
        var reservation = new Reservation
        {
            Id = id,
            Reference = reference,
            DateArrivee = dateArrivee,
            DateDepart = dateDepart,
            NbPersonnes = nbPersonnes,
            Statut = statut,
            MontantTotal = montantTotal,
            JetonQr = jetonQr,
            ClientId = clientId,
            EmployeId = employeId
        };

        if (nuits is not null)
        {
            foreach (var nuit in nuits)
            {
                reservation.NuitsChambres.Add(nuit);
            }
        }

        if (paiements is not null)
        {
            foreach (var paiement in paiements)
            {
                reservation.Paiements.Add(paiement);
            }
        }

        return reservation;
    }
}