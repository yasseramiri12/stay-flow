using System.Windows;
using System.Windows.Controls;

namespace HotelReservation.Desktop.Views;

public static class PasswordBoxAssistant
{
    public static readonly DependencyProperty BoundPasswordProperty = DependencyProperty.RegisterAttached("BoundPassword", typeof(string), typeof(PasswordBoxAssistant), new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBoundPasswordChanged));
    private static readonly DependencyProperty UpdatingProperty = DependencyProperty.RegisterAttached("Updating", typeof(bool), typeof(PasswordBoxAssistant), new PropertyMetadata(false));
    public static string GetBoundPassword(DependencyObject target) => (string)target.GetValue(BoundPasswordProperty);
    public static void SetBoundPassword(DependencyObject target, string value) => target.SetValue(BoundPasswordProperty, value);
    private static bool GetUpdating(DependencyObject target) => (bool)target.GetValue(UpdatingProperty);
    private static void SetUpdating(DependencyObject target, bool value) => target.SetValue(UpdatingProperty, value);
    private static void OnBoundPasswordChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not PasswordBox box) return;
        box.PasswordChanged -= OnPasswordChanged;
        if (!GetUpdating(box)) box.Password = args.NewValue?.ToString() ?? string.Empty;
        box.PasswordChanged += OnPasswordChanged;
    }
    private static void OnPasswordChanged(object sender, RoutedEventArgs args)
    {
        if (sender is not PasswordBox box) return;
        SetUpdating(box, true); SetBoundPassword(box, box.Password); SetUpdating(box, false);
    }
}
