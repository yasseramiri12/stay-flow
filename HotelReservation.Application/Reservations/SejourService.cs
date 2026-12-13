using HotelReservation.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Reservations;

public class SejourService
{
    private readonly IAppDbContext _db;

    public SejourService(IAppDbContext db)
    {
        _db = db;
    }

    public async Task ConfirmerAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await ChargerAsync(reservationId, ct);
        reservation.Confirmer();
        await _db.SaveChangesAsync(ct);
    }

    public async Task AnnulerAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await ChargerAsync(reservationId, ct);
        reservation.Annuler();
        await _db.SaveChangesAsync(ct);
    }

    public async Task CheckInAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await ChargerAsync(reservationId, ct);
        reservation.CheckIn();

        foreach (var chambre in reservation.Nuits.Select(n => n.Chambre).Distinct())
            chambre.MarquerOccupee();

        await _db.SaveChangesAsync(ct);
    }

    public async Task CheckOutAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await ChargerAsync(reservationId, ct);

        if (reservation.CalculerSolde() > 0)
            throw new InvalidOperationException(
                $"Check-out impossible : il reste {reservation.CalculerSolde()} à payer.");

        reservation.CheckOut();

        foreach (var chambre in reservation.Nuits.Select(n => n.Chambre).Distinct())
            chambre.MarquerANettoyer();

        await _db.SaveChangesAsync(ct);
    }

    private async Task<Domain.Entities.Reservation> ChargerAsync(Guid id, CancellationToken ct)
    {
        return await _db.Reservations
            .Include(r => r.Nuits).ThenInclude(n => n.Chambre)
            .Include(r => r.Paiements)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new KeyNotFoundException($"Réservation introuvable : {id}.");
    }
}
