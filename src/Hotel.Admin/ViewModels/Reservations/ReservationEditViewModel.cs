using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;

namespace Hotel.Admin.ViewModels.Reservations;

public sealed class ReservationEditViewModel : ViewModelBase
{
    private readonly IReservationService _reservationService;
    private readonly bool _isNew;
    private int _id;
    private int _customerId;
    private int _roomId;
    private DateTime? _checkIn = DateTime.Today;
    private DateTime? _checkOut = DateTime.Today.AddDays(1);
    private decimal _totalAmount;
    private string _status = ReservationStatus.Pending.ToString();
    private bool _isBusy;
    private string? _errorMessage;

    public ReservationEditViewModel(IReservationService reservationService)
    {
        _reservationService = reservationService;
        _isNew = true;
        SaveCommand = new AsyncRelayCommand<Window>(SaveAsync);
        CancelCommand = new RelayCommand<Window>(Close);
    }

    public ReservationEditViewModel(IReservationService reservationService, Reservation reservation)
    {
        _reservationService = reservationService;
        _isNew = false;
        Id = reservation.Id;
        CustomerId = reservation.CustomerId;
        RoomId = reservation.RoomId;
        CheckIn = reservation.CheckIn.ToDateTime(TimeOnly.MinValue);
        CheckOut = reservation.CheckOut.ToDateTime(TimeOnly.MinValue);
        TotalAmount = reservation.TotalAmount;
        Status = reservation.Status.ToString();
        SaveCommand = new AsyncRelayCommand<Window>(SaveAsync);
        CancelCommand = new RelayCommand<Window>(Close);
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public int CustomerId
    {
        get => _customerId;
        set => SetProperty(ref _customerId, value);
    }

    public int RoomId
    {
        get => _roomId;
        set => SetProperty(ref _roomId, value);
    }

    public DateTime? CheckIn
    {
        get => _checkIn;
        set => SetProperty(ref _checkIn, value);
    }

    public DateTime? CheckOut
    {
        get => _checkOut;
        set => SetProperty(ref _checkOut, value);
    }

    public decimal TotalAmount
    {
        get => _totalAmount;
        set => SetProperty(ref _totalAmount, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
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
        if (CustomerId <= 0 || RoomId <= 0 || CheckIn is null || CheckOut is null)
        {
            ErrorMessage = "Les informations saisies sont invalides.";
            return;
        }

        IsBusy = true;
        try
        {
            DateOnly checkIn = DateOnly.FromDateTime(CheckIn.Value.Date);
            DateOnly checkOut = DateOnly.FromDateTime(CheckOut.Value.Date);

            Reservation reservation;
            if (_isNew)
            {
                reservation = await _reservationService.CreateAsync(CustomerId, RoomId, checkIn, checkOut);
            }
            else
            {
                reservation = await _reservationService.UpdateAsync(Id, RoomId, checkIn, checkOut);
            }

            TotalAmount = reservation.TotalAmount;
            Status = reservation.Status.ToString();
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

    private static void Close(Window? window)
    {
        window?.Close();
    }

    private static string MapError(Exception exception)
    {
        if (exception is ReservationConflictException)
        {
            return "La chambre n'est pas disponible pour la période sélectionnée.";
        }

        if (exception is ReservationStateException)
        {
            return "Le statut de la réservation ne permet pas cette opération.";
        }

        if (exception is EntityInUseException)
        {
            return "Cet élément est utilisé et ne peut pas être supprimé.";
        }

        if (exception is ArgumentException)
        {
            return "Les informations saisies sont invalides.";
        }

        if (exception is KeyNotFoundException)
        {
            return "L'élément demandé est introuvable.";
        }

        return "Une erreur est survenue";
    }
}
