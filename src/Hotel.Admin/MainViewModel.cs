using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.ViewModels.Alerts;
using Hotel.Admin.ViewModels.Availability;
using Hotel.Admin.ViewModels.Customers;
using Hotel.Admin.ViewModels.Dashboard;
using Hotel.Admin.ViewModels.ImportExport;
using Hotel.Admin.ViewModels.Payments;
using Hotel.Admin.ViewModels.Reservations;
using Hotel.Admin.ViewModels.RoomTypes;
using Hotel.Admin.ViewModels.Rooms;
using Hotel.Admin.ViewModels.Users;

namespace Hotel.Admin;

public sealed class MainViewModel : ViewModelBase
{
    private object? _currentViewModel;

    public MainViewModel(INavigationService navigationService)
    {
        MenuItems = new List<MenuItem>
        {
            new("Tableau de bord", new RelayCommand(navigationService.NavigateTo<DashboardViewModel>)),
            new("Réservations", new RelayCommand(navigationService.NavigateTo<ReservationsViewModel>)),
            new("Paiements", new RelayCommand(navigationService.NavigateTo<PaymentsViewModel>)),
            new("Alertes", new RelayCommand(navigationService.NavigateTo<AlertsViewModel>)),
            new("Clients", new RelayCommand(navigationService.NavigateTo<CustomersViewModel>)),
            new("Types de chambres", new RelayCommand(navigationService.NavigateTo<RoomTypesViewModel>)),
            new("Chambres", new RelayCommand(navigationService.NavigateTo<RoomsViewModel>)),
            new("Disponibilité", new RelayCommand(navigationService.NavigateTo<AvailabilityViewModel>)),
            new("Utilisateurs", new RelayCommand(navigationService.NavigateTo<UsersViewModel>)),
            new("Import / Export", new RelayCommand(navigationService.NavigateTo<ImportExportViewModel>))
        };
        navigationService.Navigated += viewModel => CurrentViewModel = viewModel;
        navigationService.NavigateTo<DashboardViewModel>();
    }

    public IReadOnlyList<MenuItem> MenuItems { get; }

    public object? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    public sealed record MenuItem(string Label, ICommand Command);
}
