using System.Windows;
using HotelReservation.Desktop.Services;
using HotelReservation.Desktop.ViewModels;
using HotelReservation.Desktop.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace HotelReservation.Desktop;

public partial class App : Application
{
    private readonly IHost _host;

    public App()
    {
        _host = Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<IAuthSession, AuthSession>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddHttpClient<IApiClient, ApiClient>(client =>
                {
                    var baseUrl = context.Configuration["ApiBaseUrl"];
                    if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
                        throw new InvalidOperationException("ApiBaseUrl doit contenir une URL absolue dans appsettings.json.");
                    client.BaseAddress = uri;
                    client.Timeout = TimeSpan.FromSeconds(30);
                });
                services.AddTransient<LoginViewModel>();
                services.AddTransient<MainWindow>();
                services.AddTransient<DashboardService>();
                services.AddTransient<DashboardViewModel>();
                services.AddTransient<ReservationsService>();
                services.AddTransient<OperationsService>();
                services.AddSingleton<IReservationWindowService, ReservationWindowService>();
                services.AddTransient<ReservationsViewModel>();
                services.AddTransient<ReservationDetailWindow>();
                services.AddTransient<WalkInViewModel>();
                services.AddTransient<CheckInViewModel>();
                services.AddTransient<PaymentsViewModel>();
                services.AddTransient<RoomsViewModel>();
                services.AddTransient<AlertsViewModel>();
                services.AddTransient<ShellViewModel>();
                services.AddTransient<ShellWindow>();
            })
            .Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        await _host.StartAsync();
        var window = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        var navigation = _host.Services.GetRequiredService<INavigationService>();
        navigation.ShellRequested += ShowShell;
        navigation.LoginRequested += ShowLogin;
        window.Show();
        base.OnStartup(e);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        await _host.StopAsync(TimeSpan.FromSeconds(3));
        _host.Dispose();
        base.OnExit(e);
    }

    private void ShowShell()
    {
        Dispatcher.Invoke(() =>
        {
            var shell = _host.Services.GetRequiredService<ShellWindow>();
            var previous = MainWindow;
            MainWindow = shell;
            shell.Show();
            previous?.Close();
        });
    }

    private void ShowLogin()
    {
        Dispatcher.Invoke(() =>
        {
            var login = _host.Services.GetRequiredService<MainWindow>();
            var previous = MainWindow;
            MainWindow = login;
            login.Show();
            previous?.Close();
        });
    }
}
