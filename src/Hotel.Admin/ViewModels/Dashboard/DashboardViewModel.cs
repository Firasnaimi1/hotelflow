using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Dashboard;

namespace Hotel.Admin.ViewModels.Dashboard;

public sealed class DashboardViewModel : ViewModelBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IAlertService _alertService;
    private DateTime? _from = DateTime.Today.AddDays(-30);
    private DateTime? _to = DateTime.Today;
    private int _totalReservations;
    private int _confirmedReservations;
    private decimal _totalRevenue;
    private double _occupancyRate;
    private int _pendingPayments;
    private int _alertsCount;
    private bool _isBusy;
    private string? _errorMessage;

    public DashboardViewModel(IDashboardService dashboardService, IAlertService alertService)
    {
        _dashboardService = dashboardService;
        _alertService = alertService;
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        _ = LoadAsync();
    }

    public DateTime? From
    {
        get => _from;
        set => SetProperty(ref _from, value);
    }

    public DateTime? To
    {
        get => _to;
        set => SetProperty(ref _to, value);
    }

    public int TotalReservations
    {
        get => _totalReservations;
        private set => SetProperty(ref _totalReservations, value);
    }

    public int ConfirmedReservations
    {
        get => _confirmedReservations;
        private set => SetProperty(ref _confirmedReservations, value);
    }

    public decimal TotalRevenue
    {
        get => _totalRevenue;
        private set => SetProperty(ref _totalRevenue, value);
    }

    public double OccupancyRate
    {
        get => _occupancyRate;
        private set => SetProperty(ref _occupancyRate, value);
    }

    public int PendingPayments
    {
        get => _pendingPayments;
        private set => SetProperty(ref _pendingPayments, value);
    }

    public int AlertsCount
    {
        get => _alertsCount;
        private set => SetProperty(ref _alertsCount, value);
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

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            DateOnly from = DateOnly.FromDateTime((From ?? DateTime.Today).Date);
            DateOnly to = DateOnly.FromDateTime((To ?? DateTime.Today).Date);
            DashboardStats stats = await _dashboardService.GetStatsAsync(from, to);
            IReadOnlyList<AlertItem> alerts = await _alertService.GetAlertsAsync(to);

            TotalReservations = stats.TotalReservations;
            ConfirmedReservations = stats.ConfirmedReservations;
            TotalRevenue = stats.TotalRevenue;
            OccupancyRate = stats.OccupancyRate;
            PendingPayments = alerts.Count(alert => alert.Type == AlertType.PendingPayment);
            AlertsCount = alerts.Count;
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
}
