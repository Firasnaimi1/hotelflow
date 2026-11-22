using System.Globalization;
using System.Windows.Data;
using Hotel.Core.Common;

namespace Hotel.Admin.Converters;

public sealed class MoneyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is decimal amount ? FrenchLabels.Money(amount) : FrenchLabels.Money(0m);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string text && decimal.TryParse(text, NumberStyles.Any, CultureInfo.GetCultureInfo("fr-FR"),
            out decimal amount) ? amount : 0m;
    }
}
