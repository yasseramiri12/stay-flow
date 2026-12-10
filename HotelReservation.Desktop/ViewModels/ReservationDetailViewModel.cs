using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;
using Microsoft.Win32;

namespace HotelReservation.Desktop.ViewModels;

public partial class ReservationDetailViewModel : ObservableObject
{
    private readonly Guid _id;
    private readonly ReservationsService _service;
    private readonly IDialogService _dialogs;
    public ObservableCollection<NuitReservationDto> Nuits { get; } = [];
    public ObservableCollection<PaiementDto> Paiements { get; } = [];
    [ObservableProperty] private ReservationDetailDto? detail;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    public bool HasChanged { get; private set; }

    public ReservationDetailViewModel(Guid id, ReservationsService service, IDialogService dialogs)
    {
        _id = id; _service = service; _dialogs = dialogs;
        _ = LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true; ErrorMessage = string.Empty;
        try
        {
            Detail = await _service.ObtenirDetailAsync(_id);
            Replace(Nuits, Detail.Nuits);
            Replace(Paiements, Detail.Paiements);
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task DownloadVoucherAsync()
    {
        if (Detail is null) return;
        var dialog = new SaveFileDialog { FileName = $"{Detail.Reference}.pdf", Filter = "Document PDF (*.pdf)|*.pdf" };
        if (dialog.ShowDialog() != true) return;
        IsBusy = true;
        try
        {
            var bytes = await _service.TelechargerBonAsync(_id);
            await File.WriteAllBytesAsync(dialog.FileName, bytes);
            _dialogs.ShowInformation("Le bon de réservation a été téléchargé.");
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException or IOException) { _dialogs.ShowError(ex.Message); }
        finally { IsBusy = false; }
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> items)
    {
        target.Clear(); foreach (var item in items) target.Add(item);
    }
}
