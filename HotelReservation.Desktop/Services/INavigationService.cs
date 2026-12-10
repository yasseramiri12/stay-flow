namespace HotelReservation.Desktop.Services;

public interface INavigationService
{
    event Action? ShellRequested;
    event Action? LoginRequested;
    void ShowShell();
    void ShowLogin();
}

public sealed class NavigationService : INavigationService
{
    public event Action? ShellRequested;
    public event Action? LoginRequested;
    public void ShowShell() => ShellRequested?.Invoke();
    public void ShowLogin() => LoginRequested?.Invoke();
}
