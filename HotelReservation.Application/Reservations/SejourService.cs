using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Notifications;
using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Reservations;

public class SejourService
{
    private readonly IReservationRepository _reservations;
    private readonly IChambreRepository _chambres;
    private readonly INuitChambreRepository _nuits;
    private readonly IClientRepository _clients;
    private readonly IEmailOutboxRepository _emails;
    private readonly IJetonQrService _qrService;
    private readonly IUnitOfWork _unitOfWork;

    public SejourService(
        IReservationRepository reservations,
        IChambreRepository chambres,
        INuitChambreRepository nuits,
        IClientRepository clients,
        IEmailOutboxRepository emails,
        IJetonQrService qrService,
        IUnitOfWork unitOfWork)
    {
        _reservations = reservations;
        _chambres = chambres;
        _nuits = nuits;
        _clients = clients;
        _emails = emails;
        _qrService = qrService;
        _unitOfWork = unitOfWork;
    }

    public async Task<string> ConfirmerAsync(Guid reservationId, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await ChargerAsync(reservationId, ct);
            reservation.Confirmer();

            var jeton = _qrService.Generer(reservation.Id, reservation.Reference);
            reservation.DefinirJetonQr(jeton);

            await _reservations.MettreAJourStatutAsync(reservation, ct);
            await _reservations.MettreAJourEmployeEtJetonAsync(reservation, ct);

            var client = await _clients.ObtenirParIdAsync(reservation.ClientId, ct);
            if (client is not null && !string.IsNullOrWhiteSpace(client.Email))
            {
                await _emails.AjouterAsync(new EmailOutbox(
                    client.Email,
                    $"Confirmation de réservation {reservation.Reference}",
                    EmailTemplates.ReservationConfirmee(client.Prenom, reservation.Reference, jeton),
                    reservation.Id), ct);
            }

            await _unitOfWork.CommitAsync(ct);
            return jeton;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task AnnulerAsync(Guid reservationId, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await ChargerAsync(reservationId, ct);
            reservation.Annuler();

            foreach (var nuit in reservation.NuitsChambres)
            {
                await _nuits.LibererAsync(nuit, ct);
            }

            await _reservations.MettreAJourStatutAsync(reservation, ct);

            var client = await _clients.ObtenirParIdAsync(reservation.ClientId, ct);
            if (client is not null && !string.IsNullOrWhiteSpace(client.Email))
            {
                await _emails.AjouterAsync(new EmailOutbox(
                    client.Email,
                    $"Annulation de réservation {reservation.Reference}",
                    EmailTemplates.ReservationAnnulee(client.Prenom, reservation.Reference),
                    reservation.Id), ct);
            }

            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task CheckInAsync(Guid reservationId, Guid? employeId = null, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await ChargerAsync(reservationId, ct);
            await ExecuterCheckInAsync(reservation, employeId, ct);
            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<Guid> CheckInParQrAsync(string jetonQr, Guid? employeId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(jetonQr)
            || !_qrService.Valider(jetonQr, out var reservationId, out var reference))
        {
            throw new InvalidOperationException("Jeton QR invalide ou falsifié.");
        }

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await ChargerAsync(reservationId, ct);
            if (!string.Equals(reservation.Reference, reference, StringComparison.Ordinal)
                || !string.Equals(reservation.JetonQr, jetonQr, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Le jeton QR ne correspond pas à la réservation.");
            }

            await ExecuterCheckInAsync(reservation, employeId, ct);
            await _unitOfWork.CommitAsync(ct);
            return reservation.Id;
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task CheckOutAsync(Guid reservationId, CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await ChargerAsync(reservationId, ct);

            if (reservation.CalculerSolde() > 0)
                throw new InvalidOperationException(
                    $"Impossible de faire le check-out tant que le solde restant est positif ({reservation.CalculerSolde():0.00}).");

            reservation.CheckOut();
            await _reservations.MettreAJourStatutAsync(reservation, ct);

            foreach (var chambre in reservation.NuitsChambres.Select(n => n.Chambre).DistinctBy(c => c.Id))
            {
                chambre.MarquerANettoyer();
                await _chambres.MettreAJourStatutAsync(chambre, ct);
            }

            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    private async Task ExecuterCheckInAsync(Reservation reservation, Guid? employeId, CancellationToken ct)
    {
        reservation.CheckIn();
        if (employeId.HasValue)
        {
            reservation.AssignerEmploye(employeId.Value);
            await _reservations.MettreAJourEmployeEtJetonAsync(reservation, ct);
        }

        await _reservations.MettreAJourStatutAsync(reservation, ct);

        foreach (var chambre in reservation.NuitsChambres.Select(n => n.Chambre).DistinctBy(c => c.Id))
        {
            chambre.MarquerOccupee();
            await _chambres.MettreAJourStatutAsync(chambre, ct);
        }
    }

    private async Task<Reservation> ChargerAsync(Guid reservationId, CancellationToken ct)
    {
        return await _reservations.ObtenirAvecDetailsAsync(reservationId, ct)
            ?? throw new KeyNotFoundException($"Réservation introuvable : {reservationId}.");
    }
}
