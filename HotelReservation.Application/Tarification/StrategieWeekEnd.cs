using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class StrategieWeekEnd : IStrategieTarifaire
{
    private static readonly DayOfWeek[] JoursWeekEnd = [DayOfWeek.Friday, DayOfWeek.Saturday];
    private readonly RegleTarifaire _regle;
    
    public StrategieWeekEnd(RegleTarifaire regle)
    {
        _regle = regle;
    }
    
    public decimal Calculer(ContexteTarif contexte)
    {
        if (!_regle.EstApplicable(contexte.DateNuit))
            return contexte.PrixBase;

        if (!JoursWeekEnd.Contains(contexte.DateNuit.DayOfWeek))
            return contexte.PrixBase;

        return contexte.PrixBase * _regle.Coefficient;
    }
}