using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;

namespace Hotel.Admin.ViewModels.Customers;

public sealed class CustomerEditViewModel : Hotel.Admin.Infrastructure.ViewModelBase
{
    private readonly ICustomerService _customerService;
    private int _id;
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private string _address = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;

    public CustomerEditViewModel(ICustomerService customerService, Customer? customer = null)
    {
        _customerService = customerService;
        SaveCommand = new AsyncRelayCommand<object?>(SaveAsync);
        CancelCommand = new RelayCommand<object?>(Cancel);
        if (customer is not null)
        {
            _id = customer.Id;
            _firstName = customer.FirstName;
            _lastName = customer.LastName;
            _email = customer.Email;
            _phone = customer.Phone;
            _address = customer.Address;
        }
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string FirstName
    {
        get => _firstName;
        set => SetProperty(ref _firstName, value);
    }

    public string LastName
    {
        get => _lastName;
        set => SetProperty(ref _lastName, value);
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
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
        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(FirstName))
        {
            ErrorMessage = "Le prénom est obligatoire.";
            return;
        }

        if (string.IsNullOrWhiteSpace(LastName))
        {
            ErrorMessage = "Le nom est obligatoire.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Email))
        {
            ErrorMessage = "L'adresse e-mail est obligatoire.";
            return;
        }

        IsBusy = true;
        try
        {
            var customer = new Customer
            {
                Id = Id,
                FirstName = FirstName.Trim(),
                LastName = LastName.Trim(),
                Email = Email.Trim(),
                Phone = Phone.Trim(),
                Address = _address
            };

            if (Id == 0)
            {
                await _customerService.CreateAsync(customer, default);
            }
            else
            {
                await _customerService.UpdateAsync(customer, default);
            }

            Close(parameter, true);
        }
        catch (InvalidOperationException)
        {
            ErrorMessage = "Cette adresse e-mail est déjà utilisée.";
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Client introuvable.";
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
