using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Paiement
{
    public Guid Id { get; private set; }
    public decimal Montant { get; private set; }
    public ModePaiement ModePaiement { get; private set; }
    public StatutPaiement Statut { get; private set; }
    public DateTime DatePaiement { get; private set; }
    
    public Guid ReservationId { get; private set; }
    public Reservation Reservation { get; private set; } = null!;
    
    private Paiement() { }
    
    public Paiement(decimal montant, ModePaiement modePaiement, StatutPaiement statut, DateTime datePaiement, Guid reservationId)
    {
        if (montant <= 0)
            throw new ArgumentException("Le montant du paiement doit être supérieur à zéro.");
        
        Id = Guid.NewGuid();
        Montant = montant;
        ModePaiement = modePaiement;
        Statut = statut;
        DatePaiement = datePaiement;
        ReservationId = reservationId;
    }
    
    public void Valider()
    {
        if (Statut != StatutPaiement.EnAttente)
            throw new InvalidOperationException(
                $"Impossible de valider un paiement au statut {Statut}.");

        Statut = StatutPaiement.Valide;
    }

    public void Rembourser()
    {
        if (Statut != StatutPaiement.Valide)
            throw new InvalidOperationException(
                $"Impossible de rembourser un paiement au statut {Statut}.");

        Statut = StatutPaiement.Rembourse;
    }

    internal static Paiement Reconstituer(
        Guid id,
        decimal montant,
        ModePaiement modePaiement,
        StatutPaiement statut,
        DateTime datePaiement,
        Guid reservationId)
    {
        return new Paiement
        {
            Id = id,
            Montant = montant,
            ModePaiement = modePaiement,
            Statut = statut,
            DatePaiement = datePaiement,
            ReservationId = reservationId
        };
    }
}