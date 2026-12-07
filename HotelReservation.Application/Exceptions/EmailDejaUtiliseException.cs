namespace HotelReservation.Application.Exceptions;

public class EmailDejaUtiliseException : Exception
{
    public EmailDejaUtiliseException(string email)
        : base($"L'adresse e-mail '{email}' est déjà utilisée.")
    {
    }
}
