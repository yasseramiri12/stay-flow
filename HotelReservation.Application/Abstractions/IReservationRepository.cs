using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Abstractions;

public interface IReservationRepository
{
    Task<Reservation?> ObtenirAvecDetailsAsync(Guid id, CancellationToken ct = default);
    Task<Reservation?> ObtenirAvecPaiementsAsync(Guid id, CancellationToken ct = default);
    Task<Reservation?> ObtenirAvecPaiementsPourMiseAJourAsync(Guid id, CancellationToken ct = default);
    Task<Reservation?> ObtenirParReferenceAsync(string reference, CancellationToken ct = default);
    Task<List<Reservation>> ListerParClientAsync(Guid clientId, CancellationToken ct = default);
    Task<List<Reservation>> RechercherAsync(StatutReservation? statut = null, DateTime? du = null, DateTime? au = null, CancellationToken ct = default);
    Task AjouterAsync(Reservation reservation, CancellationToken ct = default);
    Task MettreAJourStatutAsync(Reservation reservation, CancellationToken ct = default);
    Task MettreAJourEmployeEtJetonAsync(Reservation reservation, CancellationToken ct = default);
}
