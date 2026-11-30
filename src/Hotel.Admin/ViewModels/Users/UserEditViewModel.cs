using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;

namespace Hotel.Admin.ViewModels.Users;

public sealed class UserEditViewModel : ViewModelBase
{
    private readonly IUserService _userService;
    private int _id;
    private string _email = string.Empty;
    private UserRole _role;
    private bool _isActive = true;
    private string? _password;
    private string? _confirmPassword;
    private bool _isBusy;
    private string? _errorMessage;

    public UserEditViewModel(IUserService userService, AppUser? user = null)
    {
        _userService = userService;
        SaveCommand = new AsyncRelayCommand<object?>(SaveAsync);
        CancelCommand = new RelayCommand<object?>(Cancel);
        if (user is not null)
        {
            _id = user.Id;
            _email = user.Email;
            _role = user.Role;
            _isActive = user.IsActive;
        }
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public UserRole Role
    {
        get => _role;
        set => SetProperty(ref _role, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public string? Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public string? ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    private async Task SaveAsync(object? parameter)
    {
        ReadPasswords(parameter);
        ErrorMessage = null;
        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = "Les mots de passe ne correspondent pas.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Email))
        {
            ErrorMessage = "L'adresse e-mail est obligatoire.";
            return;
        }

        if (Id == 0 && string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Le mot de passe est obligatoire.";
            return;
        }

        IsBusy = true;
        try
        {
            var user = new AppUser
            {
                Id = Id,
                Email = Email.Trim(),
                FullName = Email.Trim(),
                Role = Role,
                IsActive = IsActive
            };

            if (Id == 0)
            {
                await _userService.CreateAsync(user, Password!, default);
            }
            else
            {
                await _userService.UpdateAsync(user, string.IsNullOrEmpty(Password) ? null : Password, default);
            }

            Close(parameter, true);
        }
        catch (EmailAlreadyUsedException)
        {
            ErrorMessage = "Cette adresse e-mail est déjà utilisée.";
        }
        catch (EntityNotFoundException)
        {
            ErrorMessage = "Utilisateur introuvable.";
        }
        catch (Exception)
        {
            ErrorMessage = "Une erreur est survenue";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ReadPasswords(object? parameter)
    {
        if (parameter is not Window window)
        {
            return;
        }

        if (window.FindName("PasswordBox") is PasswordBox passwordBox)
        {
            Password = passwordBox.Password;
        }

        if (window.FindName("ConfirmPasswordBox") is PasswordBox confirmPasswordBox)
        {
            ConfirmPassword = confirmPasswordBox.Password;
        }
    }

    private static void Cancel(object? parameter)
    {
        Close(parameter, false);
    }

    private static void Close(object? parameter, bool result)
    {
        if (parameter is Window window)
        {
            window.DialogResult = result;
            window.Close();
        }
    }
}
