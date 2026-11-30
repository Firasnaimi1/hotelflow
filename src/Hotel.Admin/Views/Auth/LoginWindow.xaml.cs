using System.Windows;
using Hotel.Admin.ViewModels.Auth;

namespace Hotel.Admin.Views.Auth;

public partial class LoginWindow : Window
{
    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.CloseAction = close => DialogResult = close;
        PasswordBox.PasswordChanged += (_, _) => viewModel.Password = PasswordBox.Password;
    }
}
