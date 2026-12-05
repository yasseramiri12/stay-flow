namespace HotelReservation.Application;

public interface IStrategieTarifaire
{
    decimal CalculerPrix(ContexteTarif contexte);
}