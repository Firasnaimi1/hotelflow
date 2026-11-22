using System.Windows;
using System.Windows.Controls;

namespace Hotel.Admin.Controls;

public partial class ListToolbar : UserControl
{
    public ListToolbar()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty FiltersProperty = DependencyProperty.Register(
        nameof(Filters), typeof(object), typeof(ListToolbar), new PropertyMetadata(null));

    public object Filters
    {
        get => GetValue(FiltersProperty);
        set => SetValue(FiltersProperty, value);
    }
}
