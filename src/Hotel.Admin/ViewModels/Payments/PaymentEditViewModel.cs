using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;

namespace Hotel.Admin.ViewModels.Payments;

public sealed class PaymentEditViewModel : ViewModelBase
{
    private readonly IPaymentService _paymentService;
    private int _id;
    private int _reservationId;
    private decimal _amount;
    private string _method = PaymentMethod.Cash.ToString();
    private string? _reference;
    private decimal _remaining;
    private bool _isBusy;
    private string? _errorMessage;

    public PaymentEditViewModel(IPaymentService paymentService)
    {
        _paymentService = paymentService;
        SaveCommand = new AsyncRelayCommand<Window>(SaveAsync);
        CancelCommand = new RelayCommand<Window>(Close);
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public int ReservationId
    {
        get => _reservationId;
        set
        {
            if (SetProperty(ref _reservationId, value))
            {
                _ = RefreshRemainingAsync();
            }
        }
    }

    public decimal Amount
    {
        get => _amount;
        set => SetProperty(ref _amount, value);
    }

    public string Method
    {
        get => _method;
        set => SetProperty(ref _method, value);
    }

    public string? Reference
    {
        get => _reference;
        set => SetProperty(ref _reference, value);
    }

    public decimal Remaining
    {
        get => _remaining;
        private set => SetProperty(ref _remaining, value);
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

    private async Task SaveAsync(Window? window)
    {
        if (IsBusy)
        {
            return;
        }

        ErrorMessage = null;
        if (ReservationId <= 0)
        {
            ErrorMessage = "Les informations saisies sont invalides.";
            return;
        }

        if (!Enum.TryParse(Method, true, out PaymentMethod method))
        {
            ErrorMessage = "Les informations saisies sont invalides.";
            return;
        }

        IsBusy = true;
        try
        {
            await RefreshRemainingAsync();
            await _paymentService.AddAsync(ReservationId, Amount, method, Reference);
            if (window is not null)
            {
                window.DialogResult = true;
                window.Close();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = MapError(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RefreshRemainingAsync()
    {
        if (ReservationId <= 0)
        {
            Remaining = 0m;
            return;
        }

        try
        {
            Remaining = await _paymentService.GetRemainingAsync(ReservationId);
        }
        catch (Exception)
        {
            Remaining = 0m;
        }
    }

    private static void Close(Window? window)
    {
        window?.Close();
    }

    private static string MapError(Exception exception)
    {
        if (exception is ReservationStateException)
        {
            return "Le statut de la réservation ne permet pas cette opération.";
        }

        if (exception is ArgumentException)
        {
            return "Les informations saisies sont invalides.";
        }

        if (exception is InvalidOperationException)
        {
            return "Le montant dépasse le reste à payer.";
        }

        if (exception is KeyNotFoundException)
        {
            return "L'élément demandé est introuvable.";
        }

        return "Une erreur est survenue";
    }
}
