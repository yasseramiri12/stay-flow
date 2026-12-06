
namespace HotelReservation.Application.Exceptions;

public class ClientIntrouvableException : Exception
{
    public ClientIntrouvableException(Guid clientId)
        : base($"Client introuvable : {clientId}.")
    {
    }
}
