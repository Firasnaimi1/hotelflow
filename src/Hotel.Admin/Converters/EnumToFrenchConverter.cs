using System.Globalization;
using System.Windows.Data;
using Hotel.Core.Common;
using Hotel.Core.Enums;

namespace Hotel.Admin.Converters;

public sealed class EnumToFrenchConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            ReservationStatus status => FrenchLabels.Of(status),
            RoomStatus status => FrenchLabels.Of(status),
            PaymentMethod method => FrenchLabels.Of(method),
            UserRole role => FrenchLabels.Of(role),
            AlertType type => FrenchLabels.Of(type),
            _ => value?.ToString() ?? string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
