namespace HotelReservation.Application;

public record ContexteTarif(
    DateTime DateNuit,
    DateTime DateReservation,
    int PointsFidelite,
    decimal PrixBase
);
