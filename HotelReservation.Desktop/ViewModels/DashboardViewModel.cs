using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class DashboardViewModel : ObservableObject, IDisposable
{
    private readonly DashboardService _dashboard;
    private readonly IDialogService _dialogs;
    private readonly CancellationTokenSource _lifetime = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool isBusy;

    [ObservableProperty] private int chambresTotales;
    [ObservableProperty] private int chambresDisponibles;
    [ObservableProperty] private int chambresOccupees;
    [ObservableProperty] private decimal tauxOccupation;
    [ObservableProperty] private decimal chiffreAffaires;
    [ObservableProperty] private string errorMessage = string.Empty;

    public ObservableCollection<ReservationResumeDto> Arrivees { get; } = [];
    public ObservableCollection<ReservationResumeDto> Departs { get; } = [];
    public ObservableCollection<AlerteDto> Alertes { get; } = [];
    public bool IsNotBusy => !IsBusy;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public DashboardViewModel(DashboardService dashboard, IDialogService dialogs)
    {
        _dashboard = dashboard;
        _dialogs = dialogs;
        _ = RefreshAsync(_lifetime.Token);
        _ = RefreshPeriodicallyAsync(_lifetime.Token);
    }

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var snapshot = await _dashboard.ChargerAsync(cancellationToken);
            ChambresTotales = snapshot.Indicateurs.ChambresTotales;
            ChambresDisponibles = snapshot.Indicateurs.ChambresDisponibles;
            ChambresOccupees = snapshot.Indicateurs.ChambresOccupees;
            TauxOccupation = snapshot.Indicateurs.TauxOccupationPourcent;
            ChiffreAffaires = snapshot.Indicateurs.ChiffreAffairesValide;
            Replace(Arrivees, snapshot.Arrivees);
            Replace(Departs, snapshot.Departs);
            Replace(Alertes, snapshot.Alertes);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (HttpRequestException)
        {
            ErrorMessage = "Impossible de joindre l’API. Vérifiez votre connexion.";
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.IsForbidden ? "Vous n’êtes pas autorisé à consulter ce tableau de bord." : ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task MarkAlertReadAsync(AlerteDto? alert)
    {
        if (alert is null || IsBusy) return;
        IsBusy = true;
        try
        {
            await _dashboard.MarquerAlerteLueAsync(alert.Id, _lifetime.Token);
            Alertes.Remove(alert);
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException)
        {
            _dialogs.ShowError(ex.Message);
        }
        finally { IsBusy = false; }
    }

    private async Task RefreshPeriodicallyAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
                await System.Windows.Application.Current.Dispatcher.InvokeAsync(() => RefreshCommand.Execute(null));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> values)
    {
        target.Clear();
        foreach (var value in values) target.Add(value);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
