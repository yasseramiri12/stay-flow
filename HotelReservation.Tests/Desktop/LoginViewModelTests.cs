using HotelReservation.Desktop.Services;
using HotelReservation.Desktop.ViewModels;
using HotelReservation.Desktop.Models;

namespace HotelReservation.Tests.Desktop;

public sealed class LoginViewModelTests
{
    [Fact]
    public async Task InvalidEmail_ShowsValidation_WithoutCallingApi()
    {
        var api = new FakeApiClient();
        var session = new AuthSession();
        var viewModel = new LoginViewModel(api, session, new FakeDialogs(), new FakeNavigation());
        viewModel.Email = "not-an-email";
        viewModel.Password = "password";

        await viewModel.LoginCommand.ExecuteAsync(null);

        Assert.Contains("e-mail valide", viewModel.ErrorMessage);
        Assert.Equal(0, api.PostCount);
        Assert.False(session.IsAuthenticated);
    }

    [Fact]
    public async Task ReceptionLogin_StoresTokenInMemory_AndNavigatesToShell()
    {
        var api = new FakeApiClient
        {
            LoginResponse = new LoginResponse("jwt-token", "Receptionniste", DateTime.UtcNow.AddHours(1), Guid.NewGuid(), "reception@example.test", "Réception")
        };
        var session = new AuthSession();
        var navigation = new FakeNavigation();
        var viewModel = new LoginViewModel(api, session, new FakeDialogs(), navigation)
        {
            Email = "reception@example.test",
            Password = "password"
        };

        await viewModel.LoginCommand.ExecuteAsync(null);

        Assert.Equal("jwt-token", session.Token);
        Assert.Equal("Receptionniste", session.Role);
        Assert.Equal(1, api.PostCount);
        Assert.True(navigation.ShellRequestedCount == 1);
    }

    [Fact]
    public async Task ReservationsViewModel_LoadsRowsAndEnablesOnlyValidAction()
    {
        var row = new ReservationResumeDto(Guid.NewGuid(), "RES-TEST-1", DateTime.Today, DateTime.Today.AddDays(1), 2, "EnAttente", 500m, 500m, Guid.NewGuid());
        var service = new ReservationsService(new ReservationFakeApi(row));
        var viewModel = new ReservationsViewModel(service, new AuthSession(), new FakeDialogs(), new FakeReservationWindowService());

        await viewModel.LoadCommand.ExecuteAsync(null);
        viewModel.SelectedReservation = row;

        Assert.Single(viewModel.Reservations);
        Assert.True(viewModel.CanConfirm);
        Assert.False(viewModel.CanCheckIn);
    }

    private sealed class FakeApiClient : IApiClient
    {
        public int PostCount { get; private set; }
        public LoginResponse? LoginResponse { get; init; }
        public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default) => Task.FromResult(default(T)!);
        public Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken = default)
        {
            PostCount++;
            return Task.FromResult((TResponse)(object)LoginResponse!);
        }
        public Task PostAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task PostAsync(string path, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task PutAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(string path, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(Array.Empty<byte>());
    }

    private sealed class FakeDialogs : IDialogService
    {
        public void ShowInformation(string message, string title = "StayFlow Réception") { }
        public void ShowError(string message, string title = "Une erreur est survenue") { }
        public bool Confirm(string message, string title = "Confirmation") => true;
    }

    private sealed class FakeNavigation : INavigationService
    {
        public int ShellRequestedCount { get; private set; }
        public event Action? ShellRequested;
        public event Action? LoginRequested;
        public void ShowShell() { ShellRequestedCount++; ShellRequested?.Invoke(); }
        public void ShowLogin() => LoginRequested?.Invoke();
    }

    private sealed class FakeReservationWindowService : IReservationWindowService
    {
        public void ShowDetails(ReservationDetailViewModel viewModel) { }
    }

    private sealed class ReservationFakeApi(ReservationResumeDto row) : IApiClient
    {
        public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
            => Task.FromResult((T)(object)new List<ReservationResumeDto> { row });
        public Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken = default) => Task.FromResult(default(TResponse)!);
        public Task PostAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task PostAsync(string path, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task PutAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(string path, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(Array.Empty<byte>());
    }
}
