namespace HotelReservation.Application.Exceptions;

public class ReferenceDejaUtiliseeException : Exception
{
    public ReferenceDejaUtiliseeException(string reference)
        : base($"La référence '{reference}' est déjà utilisée.")
    {
    }
}
