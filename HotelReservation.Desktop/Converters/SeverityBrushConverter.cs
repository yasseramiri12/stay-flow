using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace HotelReservation.Desktop.Converters;

public sealed class SeverityBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => (value as string) switch
        {
            "Critique" => new SolidColorBrush(Color.FromRgb(0xB7, 0x54, 0x45)),
            "Avertissement" => new SolidColorBrush(Color.FromRgb(0xBD, 0x8A, 0x38)),
            _ => new SolidColorBrush(Color.FromRgb(0x64, 0x89, 0x70))
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
