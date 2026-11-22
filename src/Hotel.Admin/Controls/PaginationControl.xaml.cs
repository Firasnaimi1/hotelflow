using System.Windows;
using System.Windows.Controls;

namespace Hotel.Admin.Controls;

public partial class PaginationControl : UserControl
{
    public PaginationControl()
    {
        InitializeComponent();
    }

    private void PageSizeComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PageSizeComboBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Content?.ToString(), out int size))
        {
            PageSize = size;
        }
    }

    public static readonly DependencyProperty PageSizeProperty = DependencyProperty.Register(
        nameof(PageSize), typeof(int), typeof(PaginationControl), new PropertyMetadata(20));

    public int PageSize
    {
        get => (int)GetValue(PageSizeProperty);
        set => SetValue(PageSizeProperty, value);
    }
}
