using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Abstractions;

public interface IAlerteRepository
{
    Task<Alerte?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExisteNonLueAsync(TypeAlerte type, Guid reservationId, CancellationToken ct = default);
    Task<List<Alerte>> ListerNonLuesAsync(CancellationToken ct = default);
    Task<List<Alerte>> ListerToutesAsync(int limite = 100, CancellationToken ct = default);
    Task AjouterAsync(Alerte alerte, CancellationToken ct = default);
    Task MarquerCommeLueAsync(Guid id, CancellationToken ct = default);
}
