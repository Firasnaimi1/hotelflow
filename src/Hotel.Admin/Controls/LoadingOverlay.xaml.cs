using System.Windows;
using System.Windows.Controls;

namespace Hotel.Admin.Controls;

public partial class LoadingOverlay : UserControl
{
    public LoadingOverlay()
    {
        InitializeComponent();
    }

    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(
        nameof(IsBusy), typeof(bool), typeof(LoadingOverlay),
        new PropertyMetadata(false, OnIsBusyChanged));

    public bool IsBusy
    {
        get => (bool)GetValue(IsBusyProperty);
        set => SetValue(IsBusyProperty, value);
    }

    private static void OnIsBusyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        ((LoadingOverlay)sender).RootGrid.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
    }
}
