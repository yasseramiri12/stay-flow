namespace HotelReservation.Application.Exceptions;

public class AucuneDisponibiliteException : Exception
{
    public AucuneDisponibiliteException()
        : base("Aucune chambre disponible pour ces dates.")
    {
    }
}