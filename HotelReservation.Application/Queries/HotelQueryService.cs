using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Tarification;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Queries;

public record DisponibiliteTypeDto(
    Guid TypeChambreId,
    string Nom,
    string Description,
    int Capacite,
    decimal PrixBase,
    string Equipements,
    int NbChambresDisponibles,
    decimal PrixEstimeSejour,
    IReadOnlyList<string> Images);

public record ReservationResumeDto(
    Guid Id,
    string Reference,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes,
    StatutReservation Statut,
    decimal MontantTotal,
    decimal SoldeRestant,
    Guid ClientId);

public record TableauDeBordDto(
    int ChambresTotales,
    int ChambresDisponibles,
    int ChambresOccupees,
    int ChambresNettoyage,
    int ChambresHorsService,
    decimal TauxOccupationPourcent,
    decimal ChiffreAffairesValide,
    int ArriveesAujourdhui,
    int AlertesNonLues);

public class HotelQueryService
{
    private readonly ITypeChambreRepository _typesChambre;
    private readonly IChambreRepository _chambres;
    private readonly IReservationRepository _reservations;
    private readonly IPaiementRepository _paiements;
    private readonly IAlerteRepository _alertes;
    private readonly MoteurTarification _moteur;

    public HotelQueryService(
        ITypeChambreRepository typesChambre,
        IChambreRepository chambres,
        IReservationRepository reservations,
        IPaiementRepository paiements,
        IAlerteRepository alertes,
        MoteurTarification moteur)
    {
        _typesChambre = typesChambre;
        _chambres = chambres;
        _reservations = reservations;
        _paiements = paiements;
        _alertes = alertes;
        _moteur = moteur;
    }

    public async Task<List<DisponibiliteTypeDto>> RechercherDisponibilitesAsync(
        DateTime arrivee,
        DateTime depart,
        int nbPersonnes,
        int pointsFidelite = 0,
        CancellationToken ct = default)
    {
        if (depart.Date <= arrivee.Date)
            throw new ArgumentException("La date de départ doit être après la date d'arrivée.");
        if (nbPersonnes <= 0)
            throw new ArgumentException("Le nombre de personnes doit être supérieur à zéro.");

        var types = await _typesChambre.ListerAvecReglesEtImagesAsync(ct);
        var resultat = new List<DisponibiliteTypeDto>();
        var maintenant = DateTime.UtcNow;

        foreach (var type in types.Where(t => t.Capacite >= nbPersonnes))
        {
            var disponibles = await _chambres.CompterDisponiblesParTypeAsync(type.Id, arrivee.Date, depart.Date, ct);
            if (disponibles <= 0)
                continue;

            var prixEstime = _moteur.CalculerPrixSejour(type, arrivee.Date, depart.Date, maintenant, pointsFidelite);
            var images = type.Images.OrderBy(i => i.Ordre).Select(i => i.Url).ToList();

            resultat.Add(new DisponibiliteTypeDto(
                type.Id,
                type.Nom,
                type.Description,
                type.Capacite,
                type.PrixBase,
                type.Equipements,
                disponibles,
                prixEstime,
                images));
        }

        return resultat;
    }

    public async Task<List<ReservationResumeDto>> ObtenirReservationsClientAsync(
        Guid clientId,
        CancellationToken ct = default)
    {
        var reservations = await _reservations.ListerParClientAsync(clientId, ct);
        return await ConstruireResumesAsync(reservations, ct);
    }

    public async Task<List<ReservationResumeDto>> RechercherReservationsAsync(
        StatutReservation? statut = null,
        DateTime? du = null,
        DateTime? au = null,
        CancellationToken ct = default)
    {
        var reservations = await _reservations.RechercherAsync(statut, du, au, ct);
        return await ConstruireResumesAsync(reservations, ct);
    }

    public async Task<TableauDeBordDto> ObtenirTableauDeBordAsync(
        DateTime? dateUtc = null,
        CancellationToken ct = default)
    {
        var aujourdhui = (dateUtc ?? DateTime.UtcNow).Date;
        var chambres = await _chambres.ListerToutesAsync(ct);

        var totales = chambres.Count;
        var disponibles = chambres.Count(c => c.Statut == StatutChambre.Disponible);
        var occupees = chambres.Count(c => c.Statut == StatutChambre.Occupee);
        var nettoyage = chambres.Count(c => c.Statut == StatutChambre.Nettoyage);
        var horsService = chambres.Count(c => c.Statut == StatutChambre.HorsService);

        var actives = totales - horsService;
        var tauxOccupation = actives == 0
            ? 0m
            : Math.Round((decimal)occupees / actives * 100m, 2, MidpointRounding.AwayFromZero);

        var chiffreAffaires = await _paiements.SommeValideeAsync(ct: ct);

        var reservations = await _reservations.RechercherAsync(du: aujourdhui, au: aujourdhui, ct: ct);
        var arriveesAujourdhui = reservations.Count(r =>
            r.DateArrivee.Date == aujourdhui
            && r.Statut is StatutReservation.Confirmee or StatutReservation.CheckIn);

        var alertesNonLues = (await _alertes.ListerNonLuesAsync(ct)).Count;

        return new TableauDeBordDto(
            totales,
            disponibles,
            occupees,
            nettoyage,
            horsService,
            tauxOccupation,
            chiffreAffaires,
            arriveesAujourdhui,
            alertesNonLues);
    }

    private async Task<List<ReservationResumeDto>> ConstruireResumesAsync(
        List<Domain.Entities.Reservation> reservations,
        CancellationToken ct)
    {
        var res = new List<ReservationResumeDto>(reservations.Count);
        foreach (var r in reservations)
        {
            var paiements = await _paiements.ListerParReservationAsync(r.Id, ct);
            var totalPaye = paiements.Where(p => p.Statut == StatutPaiement.Valide).Sum(p => p.Montant);
            res.Add(new ReservationResumeDto(
                r.Id,
                r.Reference,
                r.DateArrivee,
                r.DateDepart,
                r.NbPersonnes,
                r.Statut,
                r.MontantTotal,
                r.MontantTotal - totalPaye,
                r.ClientId));
        }
        return res;
    }
}
