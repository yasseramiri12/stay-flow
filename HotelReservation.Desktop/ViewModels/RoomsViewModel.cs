using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class RoomsViewModel : ObservableObject
{
    private readonly OperationsService _operations;
    public ObservableCollection<ChambreDto> Chambres { get; } = [];
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    public RoomsViewModel(OperationsService operations) { _operations = operations; _ = LoadAsync(); }
    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true; ErrorMessage = string.Empty;
        try { var rows = await _operations.ChambresAsync(); Chambres.Clear(); foreach (var row in rows) Chambres.Add(row); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
