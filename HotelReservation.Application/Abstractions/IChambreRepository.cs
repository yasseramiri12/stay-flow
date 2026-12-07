using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface IChambreRepository
{
    Task<Chambre?> ObtenirParIdAsync(Guid id, CancellationToken ct = default);
    Task<Chambre?> ObtenirParNumeroAsync(string numero, CancellationToken ct = default);
    Task<List<Chambre>> ListerToutesAsync(CancellationToken ct = default);
    Task<Chambre?> TrouverPremiereDisponibleAsync(Guid typeChambreId, DateTime arrivee, DateTime depart, CancellationToken ct = default);
    Task<int> CompterDisponiblesParTypeAsync(Guid typeChambreId, DateTime arrivee, DateTime depart, CancellationToken ct = default);
    Task AjouterAsync(Chambre chambre, CancellationToken ct = default);
    Task MettreAJourAsync(Chambre chambre, CancellationToken ct = default);
    Task MettreAJourStatutAsync(Chambre chambre, CancellationToken ct = default);
    Task SupprimerAsync(Guid id, CancellationToken ct = default);
}
