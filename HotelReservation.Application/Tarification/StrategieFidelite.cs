using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class StrategieFidelite : IStrategieTarifaire
{
    private readonly RegleTarifaire _regle;
    private const int SeuilPoints = 100;

    public StrategieFidelite(RegleTarifaire regle)
    {
        _regle = regle;
    }

    public decimal CalculerPrix(ContexteTarif contexte)
    {
        if (!_regle.EstApplicable(contexte.DateNuit))
            return contexte.PrixBase;
        
        if (contexte.PointsFidelite < SeuilPoints)
            return contexte.PrixBase;

        return contexte.PrixBase * _regle.Coefficient;
    }
}