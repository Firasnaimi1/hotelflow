using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Hotel.Core.Enums;

namespace Hotel.Admin.Converters;

public sealed class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        string key = value switch
        {
            ReservationStatus.Pending or RoomStatus.Maintenance or AlertType.PendingPayment => "BrushWarning",
            ReservationStatus.Confirmed or RoomStatus.Available => "BrushSuccess",
            ReservationStatus.Cancelled or RoomStatus.OutOfService or AlertType.UnconfirmedReservation => "BrushDanger",
            ReservationStatus.Completed or AlertType.ArrivalToday => "BrushInfo",
            AlertType.DepartureToday => "BrushAccent",
            _ => "BrushInfo"
        };
        object resource = Application.Current.FindResource(key);
        return resource is SolidColorBrush brush ? brush : Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
