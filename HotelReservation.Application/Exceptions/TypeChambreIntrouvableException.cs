namespace HotelReservation.Application.Exceptions;

public class TypeChambreIntrouvableException : Exception
{
    public TypeChambreIntrouvableException(Guid typeChambreId)
        : base($"Type de chambre introuvable : {typeChambreId}.")
    {
    }
}