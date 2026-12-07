using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class NuitChambre
{
    public Guid Id { get; private set; }
    public DateTime Date { get; private set; }
    public EtatNuit Etat { get; private set; } = EtatNuit.Libre;
    public decimal PrixApplique { get; private set; }
    
    public Guid ChambreId { get; private set; }
    public Chambre Chambre { get; private set; } = null!;
    
    public Guid? ReservationId { get; private set; }
    public Reservation? Reservation { get; private set; }
   
    private NuitChambre (){}
    
    public NuitChambre(DateTime date, decimal prixApplique,Guid chambreId)
    {
        if (prixApplique < 0)
            throw new ArgumentException("Le prix appliqué ne peut pas être négatif.");
        
        Id = Guid.NewGuid();
        Date = date.Date;
        ChambreId = chambreId;
        PrixApplique = prixApplique;
    }
    
    public void Reserver(Guid reservationId, decimal prix)
    {
        if (prix < 0)
            throw new ArgumentException("Le prix appliqué ne peut pas être négatif.");
        
        if (Etat != EtatNuit.Libre)
            throw new InvalidOperationException(
                $"Impossible de réserver une nuit qui n'est pas libre. État actuel : {Etat}.");

        ReservationId = reservationId;
        PrixApplique = prix;
        Etat = EtatNuit.Reservee;
    }

    public void Liberer()
    {
        if (Etat == EtatNuit.Bloquee)
            throw new InvalidOperationException(
                $"Impossible de libérer une nuit qui est bloquée. État actuel : {Etat}.");
        ReservationId = null;
        Etat = EtatNuit.Libre;
    }
    
    public void Debloquer()
    {
        if (Etat != EtatNuit.Bloquee)
            throw new InvalidOperationException(
                $"Impossible de débloquer une nuit qui n'est pas bloquée. État actuel : {Etat}.");

        Etat = EtatNuit.Libre;
    }
    
    public void Bloquer()
    {
        if (Etat != EtatNuit.Libre)
            throw new InvalidOperationException(
                $"Impossible de bloquer une nuit qui n'est pas libre. État actuel : {Etat}.");

        Etat = EtatNuit.Bloquee;
    }

    internal static NuitChambre Reconstituer(
        Guid id,
        DateTime date,
        EtatNuit etat,
        decimal prixApplique,
        Guid chambreId,
        Guid? reservationId,
        Chambre? chambre = null)
    {
        var nuit = new NuitChambre
        {
            Id = id,
            Date = date,
            Etat = etat,
            PrixApplique = prixApplique,
            ChambreId = chambreId,
            ReservationId = reservationId
        };
        if (chambre is not null)
        {
            nuit.Chambre = chambre;
        }
        return nuit;
    }
}