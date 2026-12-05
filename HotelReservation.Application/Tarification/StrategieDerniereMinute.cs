using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class StrategieDerniereMinute : IStrategieTarifaire
{
    private readonly RegleTarifaire _regle;
    private const int SeuilJours = 3;
    
    public StrategieDerniereMinute(RegleTarifaire regle)
    {
        _regle = regle;
    }
    
    public decimal CalculerPrix(ContexteTarif contexte)
    {
        if (!_regle.EstApplicable(contexte.DateNuit))
        {
            return contexte.PrixBase;
        }

        var joursAvantArrivee = (contexte.DateNuit.Date - contexte.DateReservation.Date).Days;

        if (joursAvantArrivee >= SeuilJours)
        {
            return contexte.PrixBase;
        }

        return contexte.PrixBase * _regle.Coefficient;
    }
}