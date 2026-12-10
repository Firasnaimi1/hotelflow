using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.Views.Payments;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Payments;

namespace Hotel.Admin.ViewModels.Payments;

public sealed class PaymentsViewModel : ViewModelBase
{
    private readonly IPaymentService _paymentService;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private Payment? _selectedItem;
    private bool _isBusy;
    private string? _errorMessage;
    private int? _reservationIdFilter;
    private string _methodFilter = string.Empty;

    public PaymentsViewModel(IPaymentService paymentService)
    {
        _paymentService = paymentService;
        Items = new ObservableCollection<Payment>();
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new RelayCommand(Edit);
        DeleteCommand = new RelayCommand(Delete);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        SaveCommand = new AsyncRelayCommand(AddAsync);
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

    public ObservableCollection<Payment> Items { get; }

    public Payment? SelectedItem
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

    public int? ReservationIdFilter
    {
        get => _reservationIdFilter;
        set => SetProperty(ref _reservationIdFilter, value);
    }

    public string MethodFilter
    {
        get => _methodFilter;
        set => SetProperty(ref _methodFilter, value);
    }

    public ICommand AddCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand SortCommand { get; }

    public ICommand SaveCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            PaymentListOptions options = new PaymentListOptions
            {
                Search = SearchText,
                SortBy = SortBy,
                SortDescending = SortDescending,
                Page = CurrentPage > 0 ? CurrentPage : 1,
                PageSize = PageSize > 0 ? PageSize : 20,
                ReservationId = ReservationIdFilter,
                Method = ParseMethodFilter(MethodFilter)
            };

            PagedResult<Payment> result = await _paymentService.GetPagedAsync(options);
            Items.Clear();
            foreach (Payment payment in result.Items)
            {
                Items.Add(payment);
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
        PaymentEditViewModel viewModel = new PaymentEditViewModel(_paymentService);
        PaymentEditDialog dialog = new PaymentEditDialog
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

    private void Edit()
    {
        ErrorMessage = "Un paiement est immuable et ne peut pas être modifié.";
    }

    private void Delete()
    {
        ErrorMessage = "Un paiement est immuable et ne peut pas être supprimé.";
    }

    private static PaymentMethod? ParseMethodFilter(string? methodFilter)
    {
        if (string.IsNullOrWhiteSpace(methodFilter))
        {
            return null;
        }

        if (Enum.TryParse(methodFilter, true, out PaymentMethod method))
        {
            return method;
        }

        return null;
    }
}
