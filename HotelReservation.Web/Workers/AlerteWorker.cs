using HotelReservation.Application.Alertes;

namespace HotelReservation.Web.Workers;

public sealed class AlerteWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AlerteWorker> _logger;

    public AlerteWorker(IServiceScopeFactory scopeFactory, ILogger<AlerteWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));

        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var alerteService = scope.ServiceProvider.GetRequiredService<AlerteService>();
                var creees = await alerteService.GenererAlertesAsync(ct: stoppingToken);
                if (creees > 0)
                {
                    _logger.LogInformation("AlerteWorker : {Count} alerte(s) générée(s).", creees);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la génération automatique des alertes.");
            }
        }
    }
}
