namespace HotelReservation.Application.Tarification;

public record ContexteTarif(
    DateTime DateNuit,
    DateTime DateReservation,
    int PointsFidelite,
    decimal PrixBase
);
