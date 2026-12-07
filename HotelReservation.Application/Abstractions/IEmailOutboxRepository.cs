using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface IEmailOutboxRepository
{
    Task AjouterAsync(EmailOutbox email, CancellationToken ct = default);
    Task<List<EmailOutbox>> ListerAEnvoyerAsync(int limite = 50, CancellationToken ct = default);
    Task MettreAJourAsync(EmailOutbox email, CancellationToken ct = default);
}
