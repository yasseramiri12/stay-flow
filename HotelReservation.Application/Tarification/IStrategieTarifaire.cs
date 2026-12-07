namespace HotelReservation.Application.Tarification;

public interface IStrategieTarifaire
{
    decimal Calculer(ContexteTarif contexte);
}