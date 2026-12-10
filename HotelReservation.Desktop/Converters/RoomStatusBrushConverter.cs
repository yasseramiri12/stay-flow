using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace HotelReservation.Desktop.Converters;

public sealed class RoomStatusBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => (value?.ToString()) switch
    {
        "Disponible" => new SolidColorBrush(Color.FromRgb(226, 241, 229)),
        "Occupee" or "Occupée" => new SolidColorBrush(Color.FromRgb(246, 232, 214)),
        "Nettoyage" => new SolidColorBrush(Color.FromRgb(229, 237, 246)),
        _ => new SolidColorBrush(Color.FromRgb(244, 228, 226))
    };
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
