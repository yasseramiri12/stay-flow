using System.Windows;

namespace HotelReservation.Desktop.Services;

public interface IDialogService
{
    void ShowInformation(string message, string title = "StayFlow Réception");
    void ShowError(string message, string title = "Une erreur est survenue");
    bool Confirm(string message, string title = "Confirmation");
}

public sealed class DialogService : IDialogService
{
    public void ShowInformation(string message, string title = "StayFlow Réception")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    public void ShowError(string message, string title = "Une erreur est survenue")
        => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    public bool Confirm(string message, string title = "Confirmation")
        => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
