using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Paiements;

public class PaiementService
{
    private readonly IReservationRepository _reservations;
    private readonly IPaiementRepository _paiements;
    private readonly IUnitOfWork _unitOfWork;

    public PaiementService(
        IReservationRepository reservations,
        IPaiementRepository paiements,
        IUnitOfWork unitOfWork)
    {
        _reservations = reservations;
        _paiements = paiements;
        _unitOfWork = unitOfWork;
    }

    public async Task<decimal> EnregistrerAsync(
        Guid reservationId,
        decimal montant,
        ModePaiement mode,
        CancellationToken ct = default)
    {
        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var reservation = await _reservations.ObtenirAvecPaiementsPourMiseAJourAsync(reservationId, ct)
                ?? throw new KeyNotFoundException($"Réservation introuvable : {reservationId}.");

            if (reservation.Statut == StatutReservation.Annulee)
                throw new InvalidOperationException("Impossible d'enregistrer un paiement pour une réservation annulée.");

            var solde = reservation.CalculerSolde();
            if (montant > solde)
                throw new InvalidOperationException(
                    $"Le montant du paiement ({montant:0.00}) dépasse le solde restant ({solde:0.00}).");

            var paiement = new Paiement(montant, mode, StatutPaiement.EnAttente, DateTime.UtcNow, reservation.Id);
            paiement.Valider();

            await _paiements.AjouterAsync(paiement, ct);
            reservation.Paiements.Add(paiement);

            await _unitOfWork.CommitAsync(ct);
            return reservation.CalculerSolde();
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RembourserAsync(Guid paiementId, CancellationToken ct = default)
    {
        var paiement = await _paiements.ObtenirParIdAsync(paiementId, ct)
            ?? throw new KeyNotFoundException($"Paiement introuvable : {paiementId}.");

        paiement.Rembourser();
        await _paiements.MettreAJourStatutAsync(paiement, ct);
    }
}
