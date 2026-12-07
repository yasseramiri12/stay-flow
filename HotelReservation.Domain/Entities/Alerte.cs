using HotelReservation.Domain.Enum;

namespace HotelReservation.Domain.Entities;

public class Alerte
{
    public Guid Id { get; private set; }
    public TypeAlerte Type { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public Severite Severite { get; private set; }
    public bool EstLue { get; private set; }
    public DateTime DateCreation { get; private set; }
    
    public Guid ReservationId { get; private set; }
    public Reservation Reservation { get; private set; } = null!;
    
    private Alerte() { }
    
    public Alerte(TypeAlerte type, string message, Severite severite, Guid reservationId)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Le message de l'alerte est obligatoire.");
        
        Id = Guid.NewGuid();
        Type = type;
        Message = message;
        Severite = severite;
        EstLue = false;
        DateCreation = DateTime.UtcNow;
        ReservationId = reservationId;
    }
    
    public void MarquerCommeLue()
    {
        EstLue = true;
    }

    internal static Alerte Reconstituer(
        Guid id,
        TypeAlerte type,
        string message,
        Severite severite,
        bool estLue,
        DateTime dateCreation,
        Guid reservationId)
    {
        return new Alerte
        {
            Id = id,
            Type = type,
            Message = message,
            Severite = severite,
            EstLue = estLue,
            DateCreation = dateCreation,
            ReservationId = reservationId
        };
    }
}