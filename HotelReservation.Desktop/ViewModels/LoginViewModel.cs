using System.Net.Mail;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HotelReservation.Desktop.Models;
using HotelReservation.Desktop.Services;

namespace HotelReservation.Desktop.ViewModels;

public partial class LoginViewModel(IApiClient api, IAuthSession session, IDialogService dialogs, INavigationService navigation)
    : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string email = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private string password = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsNotBusy => !IsBusy;

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    private bool CanLogin => IsNotBusy;

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        if (string.IsNullOrWhiteSpace(Email) || !MailAddress.TryCreate(Email.Trim(), out _))
        {
            ErrorMessage = "Saisissez une adresse e-mail valide.";
            return;
        }
        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Saisissez votre mot de passe.";
            return;
        }

        IsBusy = true;
        try
        {
            var response = await api.PostAsync<LoginRequest, LoginResponse>("api/auth/login",
                new LoginRequest(Email.Trim(), Password), cancellationToken);
            if (response.Role is not ("Admin" or "Receptionniste"))
            {
                session.Clear();
                ErrorMessage = "Cette application est réservée au personnel de réception et aux administrateurs.";
                return;
            }

            session.Set(response);
            dialogs.ShowInformation($"Connecté en tant que {response.NomComplet} ({response.Role}).");
            navigation.ShowShell();
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Impossible de joindre le serveur. Vérifiez l’adresse de l’API et votre connexion.";
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            ErrorMessage = "Le serveur met trop de temps à répondre. Réessayez.";
        }
        catch (ApiException ex)
        {
            ErrorMessage = ex.IsForbidden ? "Votre rôle ne permet pas d’utiliser cette application." :
                ex.IsUnauthorized ? "Adresse e-mail ou mot de passe incorrect." : ex.Detail ?? ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
