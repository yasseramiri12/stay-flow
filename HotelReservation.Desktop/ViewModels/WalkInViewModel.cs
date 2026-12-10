using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class WalkInViewModel(OperationsService operations) : ObservableObject
{
    public ObservableCollection<DisponibiliteTypeDto> Types { get; } = [];
    [ObservableProperty] private string prenom = string.Empty;
    [ObservableProperty] private string nom = string.Empty;
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string motDePasse = string.Empty;
    [ObservableProperty] private string telephone = string.Empty;
    [ObservableProperty] private string pays = "Maroc";
    [ObservableProperty] private int personnes = 1;
    [ObservableProperty] private DateTime arrivee = DateTime.Today;
    [ObservableProperty] private DateTime depart = DateTime.Today.AddDays(1);
    [ObservableProperty] private DisponibiliteTypeDto? typeSelectionne;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private string successMessage = string.Empty;
    private Guid? clientId;

    [RelayCommand]
    private async Task RechercherAsync()
    {
        if (!ValiderDates()) return;
        await ExecuterAsync(async () =>
        {
            var result = await operations.DisponibilitesAsync(Arrivee, Depart, Personnes);
            Types.Clear(); foreach (var type in result) Types.Add(type);
            TypeSelectionne = Types.FirstOrDefault(t => t.NbChambresDisponibles > 0);
            if (Types.Count == 0) ErrorMessage = "Aucune chambre ne correspond à ces dates et à ce nombre de personnes.";
        });
    }

    [RelayCommand]
    private async Task CreerReservationAsync()
    {
        if (!ValiderDates() || TypeSelectionne is null) { ErrorMessage = "Recherchez les disponibilités et choisissez un type de chambre."; return; }
        if (TypeSelectionne.NbChambresDisponibles == 0) { ErrorMessage = "Ce type de chambre n'est plus disponible."; return; }
        if (string.IsNullOrWhiteSpace(Prenom) || string.IsNullOrWhiteSpace(Nom) || string.IsNullOrWhiteSpace(Email) || MotDePasse.Length < 8)
        { ErrorMessage = "Renseignez le prénom, le nom, l'e-mail et un mot de passe d'au moins 8 caractères."; return; }
        await ExecuterAsync(async () =>
        {
            if (clientId is null)
            {
                var client = await operations.CreerClientAsync(new(Nom.Trim(), Prenom.Trim(), Email.Trim(), MotDePasse, Telephone.Trim(), Pays.Trim()));
                clientId = client.UtilisateurId;
            }
            var result = await operations.ReserverAsync(new(clientId.Value, TypeSelectionne.TypeChambreId, Arrivee.Date, Depart.Date, Personnes));
            SuccessMessage = $"Réservation {result.Reference} créée, chambre {result.NumeroChambre}, total {result.MontantTotal:N2} MAD. Elle reste en attente de confirmation.";
        });
    }

    private bool ValiderDates()
    {
        ErrorMessage = string.Empty; SuccessMessage = string.Empty;
        if (Depart.Date <= Arrivee.Date || Arrivee.Date < DateTime.Today || Personnes < 1)
        { ErrorMessage = "Vérifiez les dates (départ après arrivée, dates futures) et le nombre de personnes."; return false; }
        return true;
    }

    private async Task ExecuterAsync(Func<Task> action)
    {
        IsBusy = true; ErrorMessage = string.Empty; SuccessMessage = string.Empty;
        try { await action(); }
        catch (Exception ex) when (ex is HttpRequestException or ApiException) { ErrorMessage = ex.Message; }
        finally { IsBusy = false; }
    }
}
