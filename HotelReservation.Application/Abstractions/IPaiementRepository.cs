using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface IPaiementRepository
{
    Task<Paiement?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Paiement>> ListerParReservationAsync(Guid reservationId, CancellationToken ct = default);
    Task<decimal> SommeValideeAsync(DateTime? du = null, DateTime? au = null, CancellationToken ct = default);
    Task AjouterAsync(Paiement paiement, CancellationToken ct = default);
    Task MettreAJourStatutAsync(Paiement paiement, CancellationToken ct = default);
}
