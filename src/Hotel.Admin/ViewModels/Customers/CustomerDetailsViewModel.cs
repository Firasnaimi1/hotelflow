using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Reservations;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Admin.ViewModels.Customers;

public sealed class CustomerDetailsViewModel : Hotel.Admin.Infrastructure.ViewModelBase
{
    private readonly ICustomerService _customerService;
    private readonly IReservationService _reservationService;
    private int _id;
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;

    public CustomerDetailsViewModel(int customerId)
    {
        _customerService = App.Services.GetRequiredService<ICustomerService>();
        _reservationService = App.Services.GetRequiredService<IReservationService>();
        _id = customerId;
        Reservations = new ObservableCollection<Reservation>();
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        CloseCommand = new RelayCommand<object?>(Close);
        _ = RefreshAsync();
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string FirstName
    {
        get => _firstName;
        private set => SetProperty(ref _firstName, value);
    }

    public string LastName
    {
        get => _lastName;
        private set => SetProperty(ref _lastName, value);
    }

    public string Email
    {
        get => _email;
        private set => SetProperty(ref _email, value);
    }

    public string Phone
    {
        get => _phone;
        private set => SetProperty(ref _phone, value);
    }

    public ObservableCollection<Reservation> Reservations { get; }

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

    public ICommand RefreshCommand { get; }

    public ICommand CloseCommand { get; }

    public async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Customer? customer = await _customerService.GetByIdAsync(Id);
            if (customer is null)
            {
                ErrorMessage = "Client introuvable.";
                return;
            }

            FirstName = customer.FirstName;
            LastName = customer.LastName;
            Email = customer.Email;
            Phone = customer.Phone;

            var options = new ReservationListOptions
            {
                CustomerId = Id,
                SortBy = "Id",
                SortDescending = true,
                Page = 1,
                PageSize = 100
            };
            PagedResult<Reservation> result = await _reservationService.GetPagedAsync(options);
            Reservations.Clear();
            foreach (Reservation reservation in result.Items)
            {
                Reservations.Add(reservation);
            }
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

    private static void Close(object? parameter)
    {
        if (parameter is Window window)
        {
            window.Close();
        }
    }
}
