using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class PaymentsViewModel : ObservableObject
{
    private readonly OperationsService _operations;
    private readonly ReservationsService _reservationsService;
    private readonly IAuthSession _session;
    private readonly IDialogService _dialogs;
    public ObservableCollection<PaiementListeDto> Paiements { get; } = [];
    public ObservableCollection<ReservationResumeDto> Reservations { get; } = [];
    public string[] Modes { get; } = ["Especes", "Carte", "Virement"];
    [ObservableProperty] private ReservationResumeDto? reservationSelectionnee;
    [ObservableProperty] private PaiementListeDto? paiementSelectionne;
    [ObservableProperty] private string montant = string.Empty;
    [ObservableProperty] private string mode = "Carte";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string successMessage = string.Empty;
    public bool IsAdmin => _session.Role == "Admin";
    public bool CanRefund => IsAdmin && PaiementSelectionne?.Statut == "Valide";

    public PaymentsViewModel(OperationsService operations, ReservationsService reservationsService, IAuthSession session, IDialogService dialogs)
    { _operations = operations; _reservationsService = reservationsService; _session = session; _dialogs = dialogs; _ = LoadAsync(); }

    partial void OnPaiementSelectionneChanged(PaiementListeDto? value) => OnPropertyChanged(nameof(CanRefund));

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true; ErrorMessage = string.Empty;
        try
        {
            var rows = await _operations.PaiementsAsync(); var reserv = await _reservationsService.RechercherAsync(null, null, null);
            Paiements.Clear(); foreach (var p in rows) Paiements.Add(p);
            Reservations.Clear(); foreach (var r in reserv.Where(r => r.SoldeRestant > 0)) Reservations.Add(r);
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task EncaisserAsync()
    {
        if (ReservationSelectionnee is null || !decimal.TryParse(Montant, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.CurrentCulture, out var value) || value <= 0 || value > ReservationSelectionnee.SoldeRestant)
        { ErrorMessage = "Choisissez une réservation et saisissez un montant positif inférieur ou égal au solde."; return; }
        IsBusy = true; ErrorMessage = string.Empty;
        try { await _operations.PaiementAsync(ReservationSelectionnee.Id, value, Mode); SuccessMessage = "Paiement enregistré."; await LoadAsync(); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RembourserAsync()
    {
        if (!CanRefund || PaiementSelectionne is null) return;
        if (!_dialogs.Confirm($"Rembourser le paiement {PaiementSelectionne.Montant:N2} MAD de {PaiementSelectionne.ReservationReference} ?")) return;
        IsBusy = true; ErrorMessage = string.Empty;
        try { await _operations.RembourserAsync(PaiementSelectionne.Id); SuccessMessage = "Remboursement enregistré."; await LoadAsync(); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
