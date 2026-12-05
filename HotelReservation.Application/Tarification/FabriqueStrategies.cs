using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Tarification;

public static class FabriqueStrategies
{
    public static IStrategieTarifaire Creer(RegleTarifaire regle) => regle.Type switch
    {
        TypeRegle.Saisonniere => new StrategieSaisonniere(regle),
        TypeRegle.WeekEnd => new StrategieWeekEnd(regle),
        TypeRegle.DerniereMinute => new StrategieDerniereMinute(regle),
        TypeRegle.Fidelite => new StrategieFidelite(regle),
        _ => throw new InvalidOperationException($"Type de règle inconnu : {regle.Type}.")
    };
}