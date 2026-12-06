namespace HotelReservation.Application.Exceptions;

public class CapaciteDepasseeException : Exception
{
    public CapaciteDepasseeException(int nbPersonnesDemandees, int capaciteMax)
        : base($"{nbPersonnesDemandees} personnes demandées, capacité maximale : {capaciteMax}.")
    {
    }
}