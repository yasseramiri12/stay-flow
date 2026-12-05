using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Tarification;

public class MoteurTarification
{
    public decimal CalculerPrixSejour(
        TypeChambre type,
        DateTime arrivee,
        DateTime depart,
        DateTime dateReservation,
        int pointsFidelite)
    {
        if (depart.Date <= arrivee.Date)
            throw new ArgumentException("La date de départ doit être après la date d'arrivée.");

        var total = 0m;

        for (var nuit = arrivee.Date; nuit < depart.Date; nuit = nuit.AddDays(1))
        {
            total += CalculerPrixNuit(type, nuit, dateReservation, pointsFidelite);
        }

        return total;
    }

    public decimal CalculerPrixNuit(
        TypeChambre type,
        DateTime nuit,
        DateTime dateReservation,
        int pointsFidelite)
    {
        var prix = type.PrixBase;

        foreach (var regle in type.ReglesTarifaires)
        {
            var strategie = FabriqueStrategies.Creer(regle);
            var contexte = new ContexteTarif(nuit, dateReservation, pointsFidelite, prix);
            prix = strategie.CalculerPrix(contexte);
        }

        return Math.Round(prix, 2, MidpointRounding.AwayFromZero);
    }
}