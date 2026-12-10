using System.Globalization;
using HotelReservation.Desktop.Models;

namespace HotelReservation.Desktop.Services;

public sealed class OperationsService(IApiClient api, IAuthSession session)
{
    public Task<LoginResponse> CreerClientAsync(InscriptionClientRequest request, CancellationToken ct = default)
        => api.PostAsync<InscriptionClientRequest, LoginResponse>("api/auth/register", request, ct);

    public Task<IReadOnlyList<DisponibiliteTypeDto>> DisponibilitesAsync(DateTime arrivee, DateTime depart, int personnes, CancellationToken ct = default)
        => GetList<DisponibiliteTypeDto>($"api/disponibilites?arrivee={arrivee:yyyy-MM-dd}&depart={depart:yyyy-MM-dd}&personnes={personnes}", ct);

    public Task<ReservationResultat> ReserverAsync(ReserverRequest request, CancellationToken ct = default)
        => api.PostAsync<ReserverRequest, ReservationResultat>("api/reservations", request, ct);

    public Task<CheckInQrResult> CheckInQrAsync(string token, CancellationToken ct = default)
        => api.PostAsync<CheckInQrRequest, CheckInQrResult>("api/sejour/check-in-qr", new(token), ct);

    public async Task<IReadOnlyList<PaiementListeDto>> PaiementsAsync(CancellationToken ct = default)
    {
        try { return await GetList<PaiementListeDto>("api/gestion/paiements", ct); }
        catch (ApiException ex) when (ex.IsForbidden && session.Role == "Receptionniste")
        {
            var reservations = await GetList<ReservationResumeDto>("api/reservations", ct);
            var details = await Task.WhenAll(reservations.Select(r => api.GetAsync<ReservationDetailDto>($"api/reservations/{r.Id}", ct)));
            return details.SelectMany(d => d.Paiements.Select(p => new PaiementListeDto(p.Id, d.Id, d.Reference, p.Montant, p.ModePaiement, p.Statut, p.DatePaiement))).ToList();
        }
    }

    public Task PaiementAsync(Guid id, decimal amount, string mode, CancellationToken ct = default)
        => api.PostAsync<PaiementRequest>($"api/reservations/{id}/paiements", new(amount, mode), ct);

    public Task<IReadOnlyList<ReservationResumeDto>> ReservationsAsync(CancellationToken ct = default)
        => GetList<ReservationResumeDto>("api/reservations", ct);

    public Task CheckInAsync(Guid id, CancellationToken ct = default)
        => api.PostAsync($"api/reservations/{id}/check-in", ct);

    public Task RembourserAsync(Guid id, CancellationToken ct = default)
        => api.PostAsync($"api/paiements/{id}/rembourser", ct);

    public async Task<IReadOnlyList<ChambreDto>> ChambresAsync(CancellationToken ct = default)
    {
        var today = DateTime.Today;
        var rooms = await GetList<PlanningChambreDto>($"api/planning?debut={today:yyyy-MM-dd}&fin={today.AddDays(1):yyyy-MM-dd}", ct);
        return rooms.Select(r => new ChambreDto(r.ChambreId, r.Numero, r.Etage, r.Statut, r.TypeChambreId)).ToList();
    }

    public Task<IReadOnlyList<AlerteDto>> AlertesAsync(bool unreadOnly, CancellationToken ct = default)
        => GetList<AlerteDto>($"api/alertes?nonLuesSeulement={unreadOnly.ToString().ToLowerInvariant()}", ct);

    public Task MarquerLueAsync(Guid id, CancellationToken ct = default) => api.PostAsync($"api/alertes/{id}/lue", ct);

    private async Task<IReadOnlyList<T>> GetList<T>(string path, CancellationToken ct)
        => await api.GetAsync<List<T>>(path, ct);
}
