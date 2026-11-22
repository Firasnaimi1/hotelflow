using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hotel.Admin.Controls;

public partial class StatusBadge : UserControl
{
    public StatusBadge()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(object), typeof(StatusBadge), new PropertyMetadata(null, OnStatusChanged));

    public object Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(StatusBadge), new PropertyMetadata("Statut", OnLabelChanged));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty ToneProperty = DependencyProperty.Register(
        nameof(Tone), typeof(Brush), typeof(StatusBadge), new PropertyMetadata(null, OnToneChanged));

    public Brush Tone
    {
        get => (Brush)GetValue(ToneProperty);
        set => SetValue(ToneProperty, value);
    }

    private static void OnStatusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((StatusBadge)sender).Label = new Converters.EnumToFrenchConverter().Convert(e.NewValue, typeof(string), string.Empty,
            System.Globalization.CultureInfo.CurrentCulture)?.ToString() ?? string.Empty;
    }

    private static void OnLabelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((StatusBadge)sender).BadgeText.Text = e.NewValue?.ToString() ?? string.Empty;
    }

    private static void OnToneChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is Brush brush)
        {
            ((StatusBadge)sender).BadgeBorder.Background = brush;
        }
    }
}
