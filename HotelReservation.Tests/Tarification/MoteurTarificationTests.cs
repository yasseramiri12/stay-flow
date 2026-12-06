using HotelReservation.Application.Tarification;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Tests.Tarification;

public class MoteurTarificationTests
{
    private readonly MoteurTarification _moteur = new();

    private static TypeChambre CreerTypeChambre(decimal prixBase = 100m, params RegleTarifaire[] regles)
    {
        var type = new TypeChambre("Standard", "Chambre standard", 2, prixBase, "WiFi");
        foreach (var regle in regles)
        {
            type.ReglesTarifaires.Add(regle);
        }
        return type;
    }

    [Fact]
    public void CalculerPrixSejour_SansRegles_Base100_2Nuits_Retourne200()
    {
        var type = CreerTypeChambre(100m);
        var arrivee = new DateTime(2026, 12, 1);
        var depart = new DateTime(2026, 12, 3);

        var total = _moteur.CalculerPrixSejour(type, arrivee, depart, new DateTime(2026, 11, 1), 0);

        Assert.Equal(200m, total);
    }

    [Fact]
    public void CalculerPrixSejour_RegleWeekEnd110_VendrediEtSamedi_Retourne220()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Week-end", TypeRegle.WeekEnd, 1.10m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        // 2026-12-04 (vendredi) et 2026-12-05 (samedi)
        var arrivee = new DateTime(2026, 12, 4);
        var depart = new DateTime(2026, 12, 6);

        var total = _moteur.CalculerPrixSejour(type, arrivee, depart, new DateTime(2026, 11, 1), 0);

        Assert.Equal(220m, total);
    }

    [Fact]
    public void CalculerPrixSejour_WeekEnd110EtSaisonniere120_SamediUniquement_Retourne132()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Week-end", TypeRegle.WeekEnd, 1.10m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Haute saison", TypeRegle.Saisonniere, 1.20m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        // 2026-12-05 (samedi), 1 nuit
        var arrivee = new DateTime(2026, 12, 5);
        var depart = new DateTime(2026, 12, 6);

        var total = _moteur.CalculerPrixSejour(type, arrivee, depart, new DateTime(2026, 11, 1), 0);

        Assert.Equal(132m, total);
    }

    [Fact]
    public void CalculerPrixSejour_RegleWeekEnd_DimancheNonMajore()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Week-end", TypeRegle.WeekEnd, 1.10m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        // 2026-12-06 est un dimanche
        var arrivee = new DateTime(2026, 12, 6);
        var depart = new DateTime(2026, 12, 7);

        var total = _moteur.CalculerPrixSejour(type, arrivee, depart, new DateTime(2026, 11, 1), 0);

        Assert.Equal(100m, total);
    }

    [Fact]
    public void CalculerPrixNuit_DerniereMinute_2JoursAvant_AppliqueCoefficient()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Dernière minute", TypeRegle.DerniereMinute, 0.80m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        var nuit = new DateTime(2026, 12, 10);
        var dateReservation = new DateTime(2026, 12, 8);

        var prix = _moteur.CalculerPrixNuit(type, nuit, dateReservation, 0);

        Assert.Equal(80m, prix);
    }

    [Fact]
    public void CalculerPrixNuit_DerniereMinute_3JoursAvant_PrixInchange()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Dernière minute", TypeRegle.DerniereMinute, 0.80m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        var nuit = new DateTime(2026, 12, 10);
        var dateReservation = new DateTime(2026, 12, 7);

        var prix = _moteur.CalculerPrixNuit(type, nuit, dateReservation, 0);

        Assert.Equal(100m, prix);
    }

    [Fact]
    public void CalculerPrixNuit_Fidelite_99Points_PrixInchange()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Fidélité", TypeRegle.Fidelite, 0.90m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        var prix = _moteur.CalculerPrixNuit(type, new DateTime(2026, 12, 10), new DateTime(2026, 11, 1), 99);

        Assert.Equal(100m, prix);
    }

    [Fact]
    public void CalculerPrixNuit_Fidelite_100Points_AppliqueCoefficient()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Fidélité", TypeRegle.Fidelite, 0.90m,
            new DateTime(2026, 12, 1), new DateTime(2026, 12, 31), type.Id));

        var prix = _moteur.CalculerPrixNuit(type, new DateTime(2026, 12, 10), new DateTime(2026, 11, 1), 100);

        Assert.Equal(90m, prix);
    }

    [Fact]
    public void CalculerPrixNuit_RegleHorsPeriode_EstIgnoree()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Saison été", TypeRegle.Saisonniere, 1.50m,
            new DateTime(2026, 7, 1), new DateTime(2026, 8, 31), type.Id));

        var nuitHorsPeriode = new DateTime(2026, 12, 10);

        var prix = _moteur.CalculerPrixNuit(type, nuitHorsPeriode, new DateTime(2026, 11, 1), 0);

        Assert.Equal(100m, prix);
    }

    [Fact]
    public void CalculerPrixNuit_RegleWeekEndHorsPeriode_EstIgnoree()
    {
        var type = CreerTypeChambre(100m);
        type.ReglesTarifaires.Add(new RegleTarifaire(
            "Week-end été", TypeRegle.WeekEnd, 1.25m,
            new DateTime(2026, 7, 1), new DateTime(2026, 8, 31), type.Id));

        // 2026-12-05 est un samedi, mais hors période juillet-août
        var samediHorsPeriode = new DateTime(2026, 12, 5);

        var prix = _moteur.CalculerPrixNuit(type, samediHorsPeriode, new DateTime(2026, 11, 1), 0);

        Assert.Equal(100m, prix);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CalculerPrixSejour_DepartInferieurOuEgalArrivee_LeveArgumentException(int decalageJours)
    {
        var type = CreerTypeChambre(100m);
        var arrivee = new DateTime(2026, 12, 10);
        var depart = arrivee.AddDays(decalageJours);

        Assert.Throws<ArgumentException>(() =>
            _moteur.CalculerPrixSejour(type, arrivee, depart, new DateTime(2026, 11, 1), 0));
    }
}
