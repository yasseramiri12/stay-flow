using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class AlertsViewModel : ObservableObject
{
    private readonly OperationsService _operations;
    public ObservableCollection<AlerteDto> Alertes { get; } = [];
    [ObservableProperty] private bool nonLuesSeulement;
    [ObservableProperty] private AlerteDto? selection;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    public AlertsViewModel(OperationsService operations) { _operations = operations; _ = LoadAsync(); }
    partial void OnNonLuesSeulementChanged(bool value) => _ = LoadAsync();
    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true; ErrorMessage = string.Empty;
        try { var rows = await _operations.AlertesAsync(NonLuesSeulement); Alertes.Clear(); foreach (var row in rows) Alertes.Add(row); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
    [RelayCommand]
    private async Task MarquerLueAsync(AlerteDto? alerte)
    {
        if (alerte is null || alerte.EstLue) return;
        IsBusy = true;
        try { await _operations.MarquerLueAsync(alerte.Id); await LoadAsync(); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
