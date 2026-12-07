using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface INuitChambreRepository
{
    Task<NuitChambre?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<List<NuitChambre>> ObtenirParChambreEtPeriodeAsync(Guid chambreId, DateTime arrivee, DateTime depart, CancellationToken ct = default);
    Task<List<NuitChambre>> ListerParPeriodeAsync(DateTime debut, DateTime fin, CancellationToken ct = default);
    Task AjouterAsync(NuitChambre nuit, CancellationToken ct = default);
    Task<bool> ReserverExistanteAsync(NuitChambre nuit, CancellationToken ct = default);
    Task MettreAJourEtatAsync(NuitChambre nuit, CancellationToken ct = default);
    Task LibererAsync(NuitChambre nuit, CancellationToken ct = default);
}
