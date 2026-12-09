using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.Views.Reservations;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Reservations;

namespace Hotel.Admin.ViewModels.Reservations;

public sealed class ReservationsViewModel : ViewModelBase
{
    private readonly IReservationService _reservationService;
    private readonly IDialogService _dialogService;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private Reservation? _selectedItem;
    private bool _isBusy;
    private string? _errorMessage;
    private string _statusFilter = string.Empty;
    private int? _customerIdFilter;

    public ReservationsViewModel(IReservationService reservationService, IDialogService dialogService)
    {
        _reservationService = reservationService;
        _dialogService = dialogService;
        Items = new ObservableCollection<Reservation>();
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand(EditAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        ConfirmCommand = new AsyncRelayCommand(ConfirmAsync);
        CancelCommand = new AsyncRelayCommand(CancelAsync);
        ViewDetailsCommand = new AsyncRelayCommand(ViewDetailsAsync);
        _ = LoadAsync();
    }

    public string? SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string SortBy
    {
        get => _sortBy;
        set => SetProperty(ref _sortBy, value);
    }

    public bool SortDescending
    {
        get => _sortDescending;
        set => SetProperty(ref _sortDescending, value);
    }

    public int CurrentPage
    {
        get => _currentPage;
        set => SetProperty(ref _currentPage, value);
    }

    public int PageSize
    {
        get => _pageSize;
        set => SetProperty(ref _pageSize, value);
    }

    public int TotalCount
    {
        get => _totalCount;
        private set => SetProperty(ref _totalCount, value);
    }

    public int TotalPages
    {
        get => _totalPages;
        private set => SetProperty(ref _totalPages, value);
    }

    public ObservableCollection<Reservation> Items { get; }

    public Reservation? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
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

    public string StatusFilter
    {
        get => _statusFilter;
        set => SetProperty(ref _statusFilter, value);
    }

    public int? CustomerIdFilter
    {
        get => _customerIdFilter;
        set => SetProperty(ref _customerIdFilter, value);
    }

    public ICommand AddCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand SortCommand { get; }

    public ICommand ConfirmCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand ViewDetailsCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            ReservationListOptions options = new ReservationListOptions
            {
                Search = SearchText,
                SortBy = SortBy,
                SortDescending = SortDescending,
                Page = CurrentPage > 0 ? CurrentPage : 1,
                PageSize = PageSize > 0 ? PageSize : 20,
                Status = ParseStatusFilter(StatusFilter),
                CustomerId = CustomerIdFilter
            };

            PagedResult<Reservation> result = await _reservationService.GetPagedAsync(options);
            Items.Clear();
            foreach (Reservation reservation in result.Items)
            {
                Items.Add(reservation);
            }

            TotalCount = result.TotalCount;
            TotalPages = result.TotalPages;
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

    private async Task SearchAsync()
    {
        CurrentPage = 1;
        await LoadAsync();
    }

    private async Task ApplySortAsync(object? parameter)
    {
        string column = parameter?.ToString() ?? "Id";
        SortDescending = string.Equals(SortBy, column, StringComparison.Ordinal) && !SortDescending;
        SortBy = column;
        CurrentPage = 1;
        await LoadAsync();
    }

    private async Task GoToNextPageAsync()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            await LoadAsync();
        }
    }

    private async Task GoToPreviousPageAsync()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            await LoadAsync();
        }
    }

    private async Task AddAsync()
    {
        await ShowEditDialogAsync(new ReservationEditViewModel(_reservationService));
    }

    private async Task EditAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await ShowEditDialogAsync(new ReservationEditViewModel(_reservationService, SelectedItem));
    }

    private async Task ShowEditDialogAsync(ReservationEditViewModel viewModel)
    {
        ReservationEditDialog dialog = new ReservationEditDialog
        {
            DataContext = viewModel,
            Owner = Application.Current.MainWindow
        };

        bool? saved = dialog.ShowDialog();
        if (saved == true)
        {
            await LoadAsync();
        }
    }

    private async Task ConfirmAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await _reservationService.ConfirmAsync(SelectedItem.Id);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = MapError(exception);
        }
    }

    private async Task CancelAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await _reservationService.CancelAsync(SelectedItem.Id);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = MapError(exception);
        }
    }

    private async Task DeleteAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        if (!await _dialogService.ConfirmAsync("Confirmer la suppression ?"))
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await _reservationService.CancelAsync(SelectedItem.Id);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            ErrorMessage = MapError(exception);
        }
    }

    private async Task ViewDetailsAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ReservationDetailsViewModel viewModel = new ReservationDetailsViewModel(SelectedItem.Id);
        ReservationDetailsView view = new ReservationDetailsView { DataContext = viewModel };
        Window window = new Window
        {
            Title = "Détails de la réservation",
            Width = 900,
            Height = 640,
            Owner = Application.Current.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = view
        };
        window.ShowDialog();
        await LoadAsync();
    }

    private static ReservationStatus? ParseStatusFilter(string? statusFilter)
    {
        if (string.IsNullOrWhiteSpace(statusFilter))
        {
            return null;
        }

        if (Enum.TryParse(statusFilter, true, out ReservationStatus status))
        {
            return status;
        }

        return null;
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
