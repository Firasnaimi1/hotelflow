using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Models.Auth;

namespace Hotel.Admin.ViewModels.Auth;

public sealed class LoginViewModel : ViewModelBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserService _currentUserService;
    private string _email = string.Empty;
    private string _password = string.Empty;
    private bool _isBusy;
    private string _errorMessage = string.Empty;

    public LoginViewModel(IAuthService authService, ICurrentUserService currentUserService)
    {
        _authService = authService;
        _currentUserService = currentUserService;
        LoginCommand = new AsyncRelayCommand(LoginAsync);
        CancelCommand = new RelayCommand(() => CloseAction?.Invoke(false));
    }

    public Action<bool>? CloseAction { get; set; }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public IAsyncRelayCommand LoginCommand { get; }

    public IRelayCommand CancelCommand { get; }

    public async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            AuthResult result = await _authService.LoginAsync(Email, Password);
            if (result.Success && result.User is not null)
            {
                _currentUserService.Set(result.User);
                CloseAction?.Invoke(true);
                return;
            }

            ErrorMessage = string.IsNullOrWhiteSpace(result.Error) ? "Identifiants invalides." : result.Error;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
