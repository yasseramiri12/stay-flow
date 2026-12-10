using System.Windows;
using HotelReservation.Desktop.ViewModels;

namespace HotelReservation.Desktop;

public partial class ShellWindow : Window
{
    public ShellWindow(ShellViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Closed += (_, _) => viewModel.Dashboard.Dispose();
    }
}
