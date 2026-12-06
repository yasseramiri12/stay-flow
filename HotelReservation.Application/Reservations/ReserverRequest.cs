namespace HotelReservation.Application.Reservations;

public record ReserverRequest(
    Guid ClientId,
    Guid TypeChambreId,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes);
