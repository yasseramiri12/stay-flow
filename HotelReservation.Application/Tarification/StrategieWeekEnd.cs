using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class StrategieWeekEnd : IStrategieTarifaire
{
    private readonly RegleTarifaire _regle;
    
    public StrategieWeekEnd(RegleTarifaire regle)
    {
        _regle = regle;
    }
    
    public decimal CalculerPrix(ContexteTarif contexte)
    {
        var jour = contexte.DateNuit.DayOfWeek;
        var estWeekEnd = jour == DayOfWeek.Friday || jour == DayOfWeek.Saturday;

        if (!estWeekEnd)
            return contexte.PrixBase;

        return contexte.PrixBase * _regle.Coefficient;
    }
}