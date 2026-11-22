using System.Globalization;
using System.Windows.Data;
using Hotel.Core.Common;

namespace Hotel.Admin.Converters;

public sealed class DateOnlyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DateOnly date ? FrenchLabels.Date(date) : string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string text && DateOnly.TryParseExact(text, "dd/MM/yyyy", CultureInfo.GetCultureInfo("fr-FR"),
            DateTimeStyles.None, out DateOnly date) ? date : DateOnly.MinValue;
    }
}
