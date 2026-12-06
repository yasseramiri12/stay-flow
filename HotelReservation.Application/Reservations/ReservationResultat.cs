namespace HotelReservation.Application.Reservations;

public record ReservationResultat(
    Guid ReservationId,
    string Reference,
    decimal MontantTotal,
    string NumeroChambre);
