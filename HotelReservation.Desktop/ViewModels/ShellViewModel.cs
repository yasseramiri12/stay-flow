using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HotelReservation.Desktop.ViewModels;

public partial class ShellViewModel : ObservableObject
{
    private readonly IAuthSession _session;
    private readonly IDialogService _dialogs;
    private readonly INavigationService _navigation;
    public DashboardViewModel Dashboard { get; }
    private readonly ReservationsViewModel _reservations;
    private readonly IServiceProvider _services;
    [ObservableProperty] private object? currentPage;

    [ObservableProperty]
    private NavigationItem? selectedItem;

    public ObservableCollection<NavigationItem> Items { get; } =
    [
        new("dashboard", "Tableau de bord", "⌂"),
        new("reservations", "Réservations", "▤"),
        new("walkin", "Réservation comptoir", "+"),
        new("checkin", "Arrivée / QR", "▦"),
        new("payments", "Paiements", "₫"),
        new("rooms", "Chambres", "▣"),
        new("alerts", "Alertes", "◉")
    ];

    public ShellViewModel(IAuthSession session, IDialogService dialogs, INavigationService navigation, DashboardViewModel dashboard, ReservationsViewModel reservations, IServiceProvider services)
    {
        _session = session;
        _dialogs = dialogs;
        _navigation = navigation;
        Dashboard = dashboard;
        _reservations = reservations;
        _services = services;
        SelectedItem = Items[0];
        CurrentPage = Dashboard;
    }

    public string NomComplet => _session.NomComplet ?? _session.Email ?? "Personnel";
    public string Role => _session.Role == "Admin" ? "Administrateur" : "Réceptionniste";
    public string TitrePage => SelectedItem?.Label ?? "Tableau de bord";

    [RelayCommand]
    private void SelectNavigation(NavigationItem? item)
    {
        if (item is null) return;
        SelectedItem = item;
        OnPropertyChanged(nameof(TitrePage));
        CurrentPage = item.Key switch
        {
            "dashboard" => Dashboard,
            "reservations" => _reservations,
            "walkin" => _services.GetRequiredService<WalkInViewModel>(),
            "checkin" => _services.GetRequiredService<CheckInViewModel>(),
            "payments" => _services.GetRequiredService<PaymentsViewModel>(),
            "rooms" => _services.GetRequiredService<RoomsViewModel>(),
            "alerts" => _services.GetRequiredService<AlertsViewModel>(),
            _ => item
        };
    }

    [RelayCommand]
    private void Logout()
    {
        if (!_dialogs.Confirm("Voulez-vous vous déconnecter ?")) return;
        _session.Clear();
        _navigation.ShowLogin();
    }

    [RelayCommand]
    private void RefreshCurrent()
    {
        switch (CurrentPage)
        {
            case DashboardViewModel: Dashboard.RefreshCommand.Execute(null); break;
            case ReservationsViewModel: _reservations.LoadCommand.Execute(null); break;
            case WalkInViewModel walkIn: walkIn.RechercherCommand.Execute(null); break;
            case PaymentsViewModel payments: payments.LoadCommand.Execute(null); break;
            case RoomsViewModel rooms: rooms.LoadCommand.Execute(null); break;
            case AlertsViewModel alerts: alerts.LoadCommand.Execute(null); break;
        }
    }
}
