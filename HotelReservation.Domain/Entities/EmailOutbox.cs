using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class EmailOutbox
{
    public Guid Id { get; private set; }
    public string Destinataire { get; private set; } = string.Empty;
    public string Sujet { get; private set; } = string.Empty;
    public string Corps { get; private set; } = string.Empty;
    public StatutEnvoi Statut { get; private set; }
    public int Tentatives { get; private set; }
    public DateTime? DateEnvoi { get; private set; }
    
    public Guid ReservationId { get; private set; }
    public Reservation Reservation { get; private set; } = null!;
    
    private EmailOutbox() { }
    
    public EmailOutbox(string destinataire, string sujet, string corps, Guid reservationId)
    {
        if (string.IsNullOrWhiteSpace(destinataire))
            throw new ArgumentException("Le destinataire est obligatoire.");
        if (string.IsNullOrWhiteSpace(sujet))
            throw new ArgumentException("Le sujet est obligatoire.");
        if (string.IsNullOrWhiteSpace(corps))
            throw new ArgumentException("Le corps du message est obligatoire.");
        
        Id = Guid.NewGuid();
        Destinataire = destinataire;
        Sujet = sujet;
        Corps = corps;
        Statut = StatutEnvoi.EnAttente;
        Tentatives = 0;
        ReservationId = reservationId;
    }
    
    public void MarquerEnvoye()
    {
        if (Statut != StatutEnvoi.EnAttente)
        {
            throw new InvalidOperationException(
                $"Impossible de marquer un email comme envoyé si son statut n'est pas 'EnAttente'. Statut actuel : {Statut}.");
        }
        Statut = StatutEnvoi.Envoye;
        DateEnvoi = DateTime.UtcNow;
    }
    
    public void MarquerEchec()
    {
        if (Statut == StatutEnvoi.Envoye)
            throw new InvalidOperationException("Impossible de marquer comme échec un email déjà envoyé.");
        Tentatives++;
        Statut = StatutEnvoi.Echec;
    }
    
    public void Reessayer()
    {
        if (Statut != StatutEnvoi.Echec)
            throw new InvalidOperationException(
                $"Impossible de réessayer un email au statut {Statut}.");
        if (Tentatives >= 3)
            throw new InvalidOperationException("Nombre maximal de tentatives atteint.");

        Statut = StatutEnvoi.EnAttente;
    }

    internal static EmailOutbox Reconstituer(
        Guid id,
        string destinataire,
        string sujet,
        string corps,
        StatutEnvoi statut,
        int tentatives,
        DateTime? dateEnvoi,
        Guid reservationId)
    {
        return new EmailOutbox
        {
            Id = id,
            Destinataire = destinataire,
            Sujet = sujet,
            Corps = corps,
            Statut = statut,
            Tentatives = tentatives,
            DateEnvoi = dateEnvoi,
            ReservationId = reservationId
        };
    }
}