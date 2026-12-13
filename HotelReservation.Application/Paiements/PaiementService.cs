using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Paiements;

public class PaiementService
{
    private readonly IAppDbContext _db;

    public PaiementService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task<decimal> EnregistrerAsync(
        Guid reservationId, decimal montant, ModePaiement mode,
        CancellationToken ct = default)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Réservation introuvable : {reservationId}.");

        if (reservation.Statut is StatutReservation.Annulee)
            throw new InvalidOperationException("Impossible de payer une réservation annulée.");

        if (montant > reservation.CalculerSolde())
            throw new InvalidOperationException("Le montant dépasse le solde restant.");

        var paiement = new Paiement(montant, mode, StatutPaiement.EnAttente,
                                    DateTime.UtcNow, reservationId);
        paiement.Valider();
        _db.Paiements.Add(paiement);

        await _db.SaveChangesAsync(ct);

        return reservation.CalculerSolde();
    }

    public async Task RembourserAsync(Guid paiementId, CancellationToken ct = default)
    {
        var paiement = await _db.Paiements
            .FirstOrDefaultAsync(p => p.Id == paiementId, ct)
            ?? throw new KeyNotFoundException($"Paiement introuvable : {paiementId}.");

        paiement.Rembourser();
        await _db.SaveChangesAsync(ct);
    }
}
