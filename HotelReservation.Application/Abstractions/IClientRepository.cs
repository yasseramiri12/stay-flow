using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface IClientRepository
{
    Task<Client?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<Client?> ObtenirParEmailAsync(string email, CancellationToken ct = default);
    Task<List<Client>> ListerTousAsync(CancellationToken ct = default);
    Task AjouterAsync(Client client, CancellationToken ct = default);
    Task MettreAJourAsync(Client client, CancellationToken ct = default);
}
