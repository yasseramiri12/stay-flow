using HotelReservation.Desktop.Models;

namespace HotelReservation.Desktop.Services;

public sealed class DashboardService(IApiClient api)
{
    public async Task<DashboardSnapshot> ChargerAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        var range = $"?du={today:yyyy-MM-dd}&au={today:yyyy-MM-dd}";
        var tasks = new Task[]
        {
            api.GetAsync<DashboardDto>("api/gestion/tableau-de-bord", cancellationToken),
            api.GetAsync<List<ReservationResumeDto>>($"api/reservations{range}", cancellationToken),
            api.GetAsync<List<AlerteDto>>("api/alertes?nonLuesSeulement=true", cancellationToken)
        };
        var dashboardTask = (Task<DashboardDto>)tasks[0];
        var reservations = await (Task<List<ReservationResumeDto>>)tasks[1];
        var alerts = await (Task<List<AlerteDto>>)tasks[2];
        DashboardDto indicators;
        try { indicators = await dashboardTask; }
        catch (ApiException ex) when (ex.IsForbidden)
        {
            var allReservationsTask = api.GetAsync<List<ReservationResumeDto>>("api/reservations", cancellationToken);
            var roomsTask = api.GetAsync<List<PlanningChambreDto>>($"api/planning?debut={today:yyyy-MM-dd}&fin={today.AddDays(1):yyyy-MM-dd}", cancellationToken);
            await Task.WhenAll(allReservationsTask, roomsTask);
            var allReservations = await allReservationsTask;
            var rooms = await roomsTask;
            var details = await Task.WhenAll(allReservations.Select(r => api.GetAsync<ReservationDetailDto>($"api/reservations/{r.Id}", cancellationToken)));
            var total = rooms.Count;
            var occupied = rooms.Count(r => r.Statut == "Occupee");
            var unavailable = rooms.Count(r => r.Statut == "HorsService");
            indicators = new DashboardDto(total, rooms.Count(r => r.Statut == "Disponible"), occupied,
                rooms.Count(r => r.Statut == "Nettoyage"), unavailable,
                total == unavailable ? 0 : Math.Round((decimal)occupied / (total - unavailable) * 100, 2),
                details.SelectMany(d => d.Paiements).Where(p => p.Statut == "Valide").Sum(p => p.Montant),
                reservations.Count(r => r.DateArrivee.Date == today && r.Statut is "Confirmee" or "CheckIn"), alerts.Count);
        }
        return new DashboardSnapshot(
            indicators,
            reservations.Where(r => r.DateArrivee.Date == today && r.Statut is "Confirmee" or "CheckIn").ToList(),
            reservations.Where(r => r.DateDepart.Date == today && r.Statut is "Confirmee" or "CheckIn").ToList(),
            alerts);
    }

    public Task MarquerAlerteLueAsync(Guid id, CancellationToken cancellationToken = default)
        => api.PostAsync($"api/alertes/{id}/lue", cancellationToken);
}
