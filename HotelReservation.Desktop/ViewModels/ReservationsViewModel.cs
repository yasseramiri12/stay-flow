using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class ReservationsViewModel : ObservableObject
{
    private readonly ReservationsService _service;
    private readonly IAuthSession _session;
    private readonly IDialogService _dialogs;
    private readonly IReservationWindowService _windows;
    private IReadOnlyList<ReservationResumeDto> _all = [];

    public ObservableCollection<ReservationResumeDto> Reservations { get; } = [];
    public string[] Statuts { get; } = ["Tous", "EnAttente", "Confirmee", "CheckIn", "Terminee", "Annulee"];

    [ObservableProperty] private ReservationResumeDto? selectedReservation;
    [ObservableProperty] private string selectedStatus = "Tous";
    [ObservableProperty] private string referenceFilter = string.Empty;
    [ObservableProperty] private DateTime? dateFrom;
    [ObservableProperty] private DateTime? dateTo;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string successMessage = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasSuccess => !string.IsNullOrWhiteSpace(SuccessMessage);
    public bool IsAdmin => _session.Role == "Admin";
    public bool CanConfirm => !IsBusy && SelectedReservation?.Statut == "EnAttente";
    public bool CanCheckIn => !IsBusy && SelectedReservation?.Statut == "Confirmee";
    public bool CanCheckOut => !IsBusy && SelectedReservation?.Statut == "CheckIn";
    public bool CanCancel => !IsBusy && SelectedReservation is { Statut: "EnAttente" or "Confirmee" };
    public bool CanCollect => !IsBusy && SelectedReservation is { SoldeRestant: > 0 };
    public bool CanShowDetails => SelectedReservation is not null;

    public ReservationsViewModel(ReservationsService service, IAuthSession session, IDialogService dialogs, IReservationWindowService windows)
    {
        _service = service;
        _session = session;
        _dialogs = dialogs;
        _windows = windows;
        _ = LoadAsync();
    }

    partial void OnSelectedReservationChanged(ReservationResumeDto? value)
    {
        OnPropertyChanged(nameof(CanConfirm));
        OnPropertyChanged(nameof(CanCheckIn));
        OnPropertyChanged(nameof(CanCheckOut));
        OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanCollect));
        OnPropertyChanged(nameof(CanShowDetails));
    }
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
    partial void OnSuccessMessageChanged(string value) => OnPropertyChanged(nameof(HasSuccess));
    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanConfirm)); OnPropertyChanged(nameof(CanCheckIn));
        OnPropertyChanged(nameof(CanCheckOut)); OnPropertyChanged(nameof(CanCancel));
        OnPropertyChanged(nameof(CanCollect)); OnPropertyChanged(nameof(CanShowDetails));
    }
    partial void OnReferenceFilterChanged(string value) => ApplyReferenceFilter();

    [RelayCommand]
    private async Task LoadAsync()
    {
        IsBusy = true; ErrorMessage = string.Empty; SuccessMessage = string.Empty;
        try
        {
            _all = await _service.RechercherAsync(SelectedStatus == "Tous" ? null : SelectedStatus, DateFrom, DateTo);
            ApplyReferenceFilter();
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }

    partial void OnSelectedStatusChanged(string value) => _ = LoadAsync();
    partial void OnDateFromChanged(DateTime? value) => _ = LoadAsync();
    partial void OnDateToChanged(DateTime? value) => _ = LoadAsync();

    private void ApplyReferenceFilter()
    {
        Reservations.Clear();
        var filtered = string.IsNullOrWhiteSpace(ReferenceFilter)
            ? _all
            : _all.Where(r => r.Reference.Contains(ReferenceFilter.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var reservation in filtered) Reservations.Add(reservation);
    }

    [RelayCommand]
    private async Task OpenDetailsAsync()
    {
        if (SelectedReservation is null) return;
        var vm = new ReservationDetailViewModel(SelectedReservation.Id, _service, _dialogs);
        _windows.ShowDetails(vm);
        if (vm.HasChanged) await LoadAsync();
    }

    [RelayCommand]
    private Task ConfirmerAsync() => RunActionAsync("confirmer", "Confirmer cette réservation ?", _service.ConfirmerAsync);
    [RelayCommand]
    private Task CheckInAsync() => RunActionAsync("check-in", "Enregistrer l’arrivée de ce client ?", _service.CheckInAsync);
    [RelayCommand]
    private Task CheckOutAsync() => RunActionAsync("check-out", "Enregistrer le départ de ce client ?", _service.CheckOutAsync);
    [RelayCommand]
    private Task AnnulerAsync() => RunActionAsync("annuler", "Annuler cette réservation ? Cette action libérera les nuits réservées.", _service.AnnulerAsync);

    private async Task RunActionAsync(string action, string confirmation, Func<Guid, CancellationToken, Task> operation)
    {
        if (SelectedReservation is null || !_dialogs.Confirm(confirmation)) return;
        IsBusy = true; ErrorMessage = string.Empty; SuccessMessage = string.Empty;
        try
        {
            await operation(SelectedReservation.Id, CancellationToken.None);
            SuccessMessage = $"Action « {action} » effectuée pour {SelectedReservation.Reference}.";
            await LoadAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
