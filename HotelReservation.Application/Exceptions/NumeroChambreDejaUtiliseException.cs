namespace HotelReservation.Application.Exceptions;

public class NumeroChambreDejaUtiliseException : Exception
{
    public NumeroChambreDejaUtiliseException(string numero)
        : base($"Le numéro de chambre '{numero}' est déjà utilisé.")
    {
    }
}
