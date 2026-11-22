using System.Reflection;
using System.Windows;
using System.Windows.Controls;

namespace Hotel.Admin.Infrastructure;

public sealed class DialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string message)
    {
        MessageBoxResult result = MessageBox.Show(message, "Confirmation", MessageBoxButton.YesNo, MessageBoxImage.Question);
        return Task.FromResult(result == MessageBoxResult.Yes);
    }

    public void ShowInfo(string message)
    {
        MessageBox.Show(message, "Information", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string message)
    {
        MessageBox.Show(message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public Task<bool?> ShowDialogAsync<TViewModel>(TViewModel viewModel)
    {
        string name = typeof(TViewModel).Name.Replace("ViewModel", "Dialog", StringComparison.Ordinal);
        Type? viewType = Assembly.GetExecutingAssembly().GetTypes()
            .FirstOrDefault(type => type.Name == name && typeof(Window).IsAssignableFrom(type));
        object content = viewType is null ? new Label { Content = name } : Activator.CreateInstance(viewType)!;
        var window = new Window
        {
            Content = content,
            DataContext = viewModel,
            Width = 480,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Application.Current.MainWindow
        };
        if (content is FrameworkElement element)
        {
            element.DataContext = viewModel;
        }
        return Task.FromResult(window.ShowDialog());
    }
}
