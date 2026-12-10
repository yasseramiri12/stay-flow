using System.Windows;
using HotelReservation.Desktop.ViewModels;

namespace HotelReservation.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape)
                PasswordInput.Clear();
        };
    }

    private void PasswordInput_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel viewModel && sender is System.Windows.Controls.PasswordBox passwordBox)
            viewModel.Password = passwordBox.Password;
    }
}
