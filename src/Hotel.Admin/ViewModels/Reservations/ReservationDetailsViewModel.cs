using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Models.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;

namespace Hotel.Admin.ViewModels.Reservations;

public sealed class ReservationDetailsViewModel : Hotel.Admin.Infrastructure.ViewModelBase
{
    private readonly int _reservationId;
    private readonly IReservationService _reservationService;
    private readonly IPaymentService _paymentService;
    private readonly IPdfService _pdfService;
    private readonly IEmailService _emailService;
    private readonly ICustomerService _customerService;
    private Reservation? _reservation;
    private decimal _totalPaid;
    private decimal _remaining;
    private string _reference = string.Empty;
    private bool _isBusy;
    private string? _errorMessage;
    private Payment? _selectedItem;

    public ReservationDetailsViewModel(int reservationId)
    {
        _reservationId = reservationId;
        _reservationService = App.Services.GetRequiredService<IReservationService>();
        _paymentService = App.Services.GetRequiredService<IPaymentService>();
        _pdfService = App.Services.GetRequiredService<IPdfService>();
        _emailService = App.Services.GetRequiredService<IEmailService>();
        _customerService = App.Services.GetRequiredService<ICustomerService>();
        Payments = new ObservableCollection<Payment>();
        RefreshCommand = new AsyncRelayCommand(RefreshAsync);
        CloseCommand = new RelayCommand<object?>(Close);
        DownloadVoucherCommand = new AsyncRelayCommand(DownloadVoucherAsync);
        SendConfirmationCommand = new AsyncRelayCommand(SendConfirmationAsync);
        _ = RefreshAsync();
    }

    public Reservation? Reservation
    {
        get => _reservation;
        private set => SetProperty(ref _reservation, value);
    }

    public ObservableCollection<Payment> Payments { get; }

    public decimal TotalPaid
    {
        get => _totalPaid;
        private set => SetProperty(ref _totalPaid, value);
    }

    public decimal Remaining
    {
        get => _remaining;
        private set => SetProperty(ref _remaining, value);
    }

    public string Reference
    {
        get => _reference;
        private set => SetProperty(ref _reference, value);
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

    public Payment? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public ICommand RefreshCommand { get; }

    public ICommand CloseCommand { get; }

    public ICommand DownloadVoucherCommand { get; }

    public ICommand SendConfirmationCommand { get; }

    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Reservation = await _reservationService.GetByIdAsync(_reservationId);
            if (Reservation is null)
            {
                ErrorMessage = "La réservation est introuvable.";
                return;
            }

            Reference = Reservation.Reference;
            IReadOnlyList<Payment> payments = await _paymentService.GetByReservationAsync(_reservationId);
            Payments.Clear();
            foreach (Payment payment in payments)
            {
                Payments.Add(payment);
            }

            TotalPaid = await _paymentService.GetTotalPaidAsync(_reservationId);
            Remaining = await _paymentService.GetRemainingAsync(_reservationId);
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

    private async Task DownloadVoucherAsync()
    {
        if (Reservation is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            byte[] content = await _pdfService.GenerateReservationVoucherAsync(Reservation.Id);
            SaveFileDialog dialog = new SaveFileDialog
            {
                FileName = $"{Reservation.Reference}.pdf",
                Filter = "PDF (*.pdf)|*.pdf",
                DefaultExt = ".pdf",
                AddExtension = true
            };

            bool? result = dialog.ShowDialog();
            if (result == true)
            {
                await File.WriteAllBytesAsync(dialog.FileName, content);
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

    private async Task SendConfirmationAsync()
    {
        if (Reservation is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            Customer? customer = await _customerService.GetByIdAsync(Reservation.CustomerId);
            if (customer is null || string.IsNullOrWhiteSpace(customer.Email))
            {
                ErrorMessage = "Le client est introuvable.";
                return;
            }

            byte[] content = await _pdfService.GenerateReservationVoucherAsync(Reservation.Id);
            EmailAttachment attachment = new EmailAttachment($"{Reservation.Reference}.pdf", content, "application/pdf");
            string subject = $"Confirmation de réservation {Reservation.Reference}";
            string body = $"Bonjour {customer.FirstName} {customer.LastName},\n\nVeuillez trouver votre bon de réservation en pièce jointe.\n\nRéférence : {Reservation.Reference}";
            _ = _emailService.SendAsync(customer.Email, subject, body, attachment);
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
            return;
        }

        if (parameter is FrameworkElement element)
        {
            Window? owner = Window.GetWindow(element);
            if (owner is not null)
            {
                owner.Close();
                return;
            }
        }

        if (Application.Current?.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) is Window activeWindow)
        {
            activeWindow.Close();
        }
    }
}
