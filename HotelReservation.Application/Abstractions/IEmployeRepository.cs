using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface IEmployeRepository
{
    Task<Employe?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<Employe?> ObtenirParEmailAsync(string email, CancellationToken ct = default);
    Task<List<Employe>> ListerTousAsync(CancellationToken ct = default);
    Task AjouterAsync(Employe employe, CancellationToken ct = default);
    Task MettreAJourAsync(Employe employe, CancellationToken ct = default);
}
