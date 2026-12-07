using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class StrategieSaisonniere : IStrategieTarifaire
{
    private readonly RegleTarifaire _regle;
    
    public StrategieSaisonniere(RegleTarifaire regle)
    {
        _regle = regle;
    }
    
    public decimal Calculer(ContexteTarif contexte)
    {
        if (!_regle.EstApplicable(contexte.DateNuit))
            return contexte.PrixBase;
        
        return contexte.PrixBase * _regle.Coefficient;
    }
    
}