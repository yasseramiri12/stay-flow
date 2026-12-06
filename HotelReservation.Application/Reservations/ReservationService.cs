using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Application.Tarification;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Reservations;

public class ReservationService
{
    private readonly IAppDbContext _db;
    private readonly MoteurTarification _moteur;

    public ReservationService(IAppDbContext db, MoteurTarification moteur)
    {
        _db = db;
        _moteur = moteur;
    }

    public async Task<ReservationResultat> ReserverAsync(
        ReserverRequest request, CancellationToken ct = default)
    {
        var arrivee = request.DateArrivee.Date;
        var depart = request.DateDepart.Date;

        if (depart <= arrivee)
            throw new ArgumentException("La date de départ doit être après la date d'arrivée.");
        if (request.NbPersonnes <= 0)
            throw new ArgumentException("Le nombre de personnes doit être supérieur à zéro.");
        if (arrivee < DateTime.UtcNow.Date)
            throw new ArgumentException("La date d'arrivée ne peut pas être dans le passé.");

        var client = await _db.Clients
            .FirstOrDefaultAsync(c => c.Id == request.ClientId, ct)
            ?? throw new ClientIntrouvableException(request.ClientId);

        var type = await _db.TypesChambre
            .Include(t => t.ReglesTarifaires)
            .FirstOrDefaultAsync(t => t.Id == request.TypeChambreId, ct)
            ?? throw new TypeChambreIntrouvableException(request.TypeChambreId);

        if (request.NbPersonnes > type.Capacite)
            throw new CapaciteDepasseeException(request.NbPersonnes, type.Capacite);

        var chambre = await _db.Chambres
            .Where(c => c.TypeChambreId == type.Id
                     && c.Statut != StatutChambre.HorsService
                     && !c.NuitsChambre.Any(n => n.Date >= arrivee
                                              && n.Date < depart
                                              && n.Etat != EtatNuit.Libre))
            .OrderBy(c => c.Numero)
            .FirstOrDefaultAsync(ct)
            ?? throw new AucuneDisponibiliteException();

        var maintenant = DateTime.UtcNow;
        var prixParNuit = new Dictionary<DateTime, decimal>();
        for (var nuit = arrivee; nuit < depart; nuit = nuit.AddDays(1))
        {
            prixParNuit[nuit] = _moteur.CalculerPrixNuit(
                type, nuit, maintenant, client.PointsFidelite);
        }
        var total = prixParNuit.Values.Sum();

        var reservation = new Reservation(
            client.Id, arrivee, depart, request.NbPersonnes, total);
        _db.Reservations.Add(reservation);

        var nuitsExistantes = await _db.NuitsChambre
            .Where(n => n.ChambreId == chambre.Id
                     && n.Date >= arrivee && n.Date < depart)
            .ToListAsync(ct);

        foreach (var (date, prix) in prixParNuit)
        {
            var nuit = nuitsExistantes.FirstOrDefault(n => n.Date == date);
            if (nuit is null)
            {
                nuit = new NuitChambre(date, prix, chambre.Id);
                _db.NuitsChambre.Add(nuit);
            }
            nuit.Reserver(reservation.Id, prix);
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AucuneDisponibiliteException();
        }

        return new ReservationResultat(
            reservation.Id, reservation.Reference, total, chambre.Numero);
    }
}
