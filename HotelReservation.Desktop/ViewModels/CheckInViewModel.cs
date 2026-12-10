using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class CheckInViewModel : ObservableObject
{
    private readonly OperationsService _operations;
    private readonly IDialogService _dialogs;
    [ObservableProperty] private string tokenQr = string.Empty;
    [ObservableProperty] private string reference = string.Empty;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string successMessage = string.Empty;
    public CheckInViewModel(OperationsService operations, IDialogService dialogs) { _operations = operations; _dialogs = dialogs; }

    [RelayCommand]
    private async Task VerifierQrAsync()
    {
        if (string.IsNullOrWhiteSpace(TokenQr)) { ErrorMessage = "Collez le jeton QR de la réservation."; return; }
        await ExecuteAsync(async () => { var result = await _operations.CheckInQrAsync(TokenQr.Trim()); SuccessMessage = $"Check-in enregistré pour la réservation {result.ReservationId}."; });
    }

    [RelayCommand]
    private async Task VerifierReferenceAsync()
    {
        if (string.IsNullOrWhiteSpace(Reference)) { ErrorMessage = "Saisissez une référence de réservation."; return; }
        await ExecuteAsync(async () =>
        {
            var rows = await _operations.ReservationsAsync();
            var item = rows.FirstOrDefault(r => string.Equals(r.Reference, Reference.Trim(), StringComparison.OrdinalIgnoreCase));
            if (item is null) { ErrorMessage = "Référence introuvable."; return; }
            if (item.Statut != "Confirmee") { ErrorMessage = $"Le check-in nécessite une réservation confirmée (statut actuel : {item.Statut})."; return; }
            if (!_dialogs.Confirm($"Enregistrer le check-in de {item.Reference} ?")) return;
            await _operations.CheckInAsync(item.Id); SuccessMessage = $"Check-in enregistré pour {item.Reference}.";
        });
    }

    private async Task ExecuteAsync(Func<Task> action)
    {
        IsBusy = true; ErrorMessage = string.Empty; SuccessMessage = string.Empty;
        try { await action(); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
