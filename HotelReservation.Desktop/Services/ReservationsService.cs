using System.Globalization;
using HotelReservation.Desktop.Models;

namespace HotelReservation.Desktop.Services;

public sealed class ReservationsService(IApiClient api)
{
    public async Task<IReadOnlyList<ReservationResumeDto>> RechercherAsync(string? statut, DateTime? du, DateTime? au,
        CancellationToken cancellationToken = default)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(statut)) query.Add($"statut={Uri.EscapeDataString(statut)}");
        if (du.HasValue) query.Add($"du={du.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        if (au.HasValue) query.Add($"au={au.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
        var suffix = query.Count == 0 ? string.Empty : "?" + string.Join("&", query);
        return await api.GetAsync<List<ReservationResumeDto>>($"api/reservations{suffix}", cancellationToken);
    }

    public Task<ReservationDetailDto> ObtenirDetailAsync(Guid id, CancellationToken cancellationToken = default)
        => api.GetAsync<ReservationDetailDto>($"api/reservations/{id}", cancellationToken);

    public Task ConfirmerAsync(Guid id, CancellationToken cancellationToken = default)
        => api.PostAsync($"api/reservations/{id}/confirmer", cancellationToken);
    public Task CheckInAsync(Guid id, CancellationToken cancellationToken = default)
        => api.PostAsync($"api/reservations/{id}/check-in", cancellationToken);
    public Task CheckOutAsync(Guid id, CancellationToken cancellationToken = default)
        => api.PostAsync($"api/reservations/{id}/check-out", cancellationToken);
    public Task AnnulerAsync(Guid id, CancellationToken cancellationToken = default)
        => api.PostAsync($"api/reservations/{id}/annuler", cancellationToken);
    public Task<byte[]> TelechargerBonAsync(Guid id, CancellationToken cancellationToken = default)
        => api.GetBytesAsync($"api/reservations/{id}/bon", cancellationToken);
}
