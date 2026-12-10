using HotelReservation.Desktop.ViewModels;

namespace HotelReservation.Desktop.Services;

public interface IReservationWindowService
{
    void ShowDetails(ReservationDetailViewModel viewModel);
}

public sealed class ReservationWindowService : IReservationWindowService
{
    public void ShowDetails(ReservationDetailViewModel viewModel)
    {
        var window = new ReservationDetailWindow { DataContext = viewModel, Owner = System.Windows.Application.Current.MainWindow };
        window.ShowDialog();
    }
}
