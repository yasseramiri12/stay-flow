using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Alertes;

public class AlerteService
{
    private readonly IReservationRepository _reservations;
    private readonly IChambreRepository _chambres;
    private readonly IAlerteRepository _alertes;

    public AlerteService(
        IReservationRepository reservations,
        IChambreRepository chambres,
        IAlerteRepository alertes)
    {
        _reservations = reservations;
        _chambres = chambres;
        _alertes = alertes;
    }

    public async Task<int> GenererAlertesAsync(DateTime? maintenantUtc = null, CancellationToken ct = default)
    {
        var aujourdhui = (maintenantUtc ?? DateTime.UtcNow).Date;
        var demain = aujourdhui.AddDays(1);
        var creees = 0;

        var toutesReservations = await _reservations.RechercherAsync(ct: ct);
        var details = new List<Reservation>();
        foreach (var r in toutesReservations)
        {
            var detail = await _reservations.ObtenirAvecDetailsAsync(r.Id, ct);
            if (detail is not null)
                details.Add(detail);
        }

        foreach (var reservation in details)
        {
            if (reservation.Statut is not (StatutReservation.Annulee or StatutReservation.Terminee))
            {
                if (reservation.DateArrivee.Date <= aujourdhui && reservation.CalculerSolde() > 0)
                {
                    if (await CreerSiAbsenteAsync(
                        TypeAlerte.ImpayeEnRetard,
                        $"Impayé de {reservation.CalculerSolde():0.00} sur la réservation {reservation.Reference}.",
                        Severite.Critique,
                        reservation.Id,
                        ct))
                    {
                        creees++;
                    }
                }

                if (reservation.Statut == StatutReservation.Confirmee && reservation.DateArrivee.Date == demain)
                {
                    if (await CreerSiAbsenteAsync(
                        TypeAlerte.ArriveeDemain,
                        $"Arrivée prévue demain pour la réservation {reservation.Reference}.",
                        Severite.Info,
                        reservation.Id,
                        ct))
                    {
                        creees++;
                    }
                }

                if (reservation.NuitsChambres.Any(n => n.Chambre?.Statut == StatutChambre.HorsService))
                {
                    if (await CreerSiAbsenteAsync(
                        TypeAlerte.Surreservation,
                        $"Conflit détecté : chambre hors service sur la réservation {reservation.Reference}.",
                        Severite.Critique,
                        reservation.Id,
                        ct))
                    {
                        creees++;
                    }
                }
            }
        }

        var chambresANettoyer = (await _chambres.ListerToutesAsync(ct))
            .Where(c => c.Statut == StatutChambre.Nettoyage)
            .ToList();

        foreach (var chambre in chambresANettoyer)
        {
            var derniereRes = details
                .Where(r => r.Statut == StatutReservation.Terminee
                         && r.NuitsChambres.Any(n => n.ChambreId == chambre.Id))
                .OrderByDescending(r => r.DateDepart)
                .FirstOrDefault();

            if (derniereRes is not null)
            {
                if (await CreerSiAbsenteAsync(
                    TypeAlerte.ChambreANettoyer,
                    $"La chambre {chambre.Numero} doit être nettoyée suite au départ ({derniereRes.Reference}).",
                    Severite.Avertissement,
                    derniereRes.Id,
                    ct))
                {
                    creees++;
                }
            }
        }

        return creees;
    }

    public Task<List<Alerte>> ListerNonLuesAsync(CancellationToken ct = default) =>
        _alertes.ListerNonLuesAsync(ct);

    public Task<List<Alerte>> ListerToutesAsync(int limite = 100, CancellationToken ct = default) =>
        _alertes.ListerToutesAsync(limite, ct);

    public async Task MarquerCommeLueAsync(Guid alerteId, CancellationToken ct = default)
    {
        var alerte = await _alertes.ObtenirParIdAsync(alerteId, ct)
            ?? throw new KeyNotFoundException($"Alerte introuvable : {alerteId}.");

        alerte.MarquerCommeLue();
        await _alertes.MarquerCommeLueAsync(alerte.Id, ct);
    }

    private async Task<bool> CreerSiAbsenteAsync(
        TypeAlerte type,
        string message,
        Severite severite,
        Guid reservationId,
        CancellationToken ct)
    {
        if (await _alertes.ExisteNonLueAsync(type, reservationId, ct))
            return false;

        var alerte = new Alerte(type, message, severite, reservationId);
        await _alertes.AjouterAsync(alerte, ct);
        return true;
    }
}
