using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.Alerts;

namespace Hotel.Admin.ViewModels.Alerts;

public sealed class AlertsViewModel : ViewModelBase
{
    private readonly IAlertService _alertService;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private AlertItem? _selectedItem;
    private bool _isBusy;
    private string? _errorMessage;
    private AlertType? _typeFilter;
    private IReadOnlyList<AlertItem> _allItems = Array.Empty<AlertItem>();

    public AlertsViewModel(IAlertService alertService)
    {
        _alertService = alertService;
        Items = new ObservableCollection<AlertItem>();
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        ViewReservationCommand = new RelayCommand(ViewReservation);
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

    public ObservableCollection<AlertItem> Items { get; }

    public AlertItem? SelectedItem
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

    public AlertType? TypeFilter
    {
        get => _typeFilter;
        set => SetProperty(ref _typeFilter, value);
    }

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand SortCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand ViewReservationCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            _allItems = await _alertService.GetAlertsAsync(DateOnly.FromDateTime(DateTime.Today));
            ApplyFiltersSortAndPage();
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
        ApplyFiltersSortAndPage();
        await Task.CompletedTask;
    }

    private async Task ApplySortAsync(object? parameter)
    {
        string column = parameter?.ToString() ?? "Id";
        SortDescending = string.Equals(SortBy, column, StringComparison.Ordinal) && !SortDescending;
        SortBy = column;
        CurrentPage = 1;
        ApplyFiltersSortAndPage();
        await Task.CompletedTask;
    }

    private async Task GoToNextPageAsync()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            ApplyFiltersSortAndPage();
        }

        await Task.CompletedTask;
    }

    private async Task GoToPreviousPageAsync()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            ApplyFiltersSortAndPage();
        }

        await Task.CompletedTask;
    }

    private void ViewReservation()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ErrorMessage = $"Réservation sélectionnée : {SelectedItem.ReservationId}.";
    }

    private void ApplyFiltersSortAndPage()
    {
        IEnumerable<AlertItem> query = _allItems;

        if (TypeFilter is AlertType typeFilter)
        {
            query = query.Where(item => item.Type == typeFilter);
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string search = SearchText.Trim();
            query = query.Where(item => item.Message.Contains(search, StringComparison.OrdinalIgnoreCase)
                || item.ReservationId.ToString().Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        bool descending = SortDescending;
        query = SortBy switch
        {
            "Type" => descending ? query.OrderByDescending(item => item.Type) : query.OrderBy(item => item.Type),
            "Date" => descending ? query.OrderByDescending(item => item.Date) : query.OrderBy(item => item.Date),
            "ReservationId" => descending ? query.OrderByDescending(item => item.ReservationId) : query.OrderBy(item => item.ReservationId),
            _ => descending ? query.OrderByDescending(item => item.ReservationId).ThenByDescending(item => item.Type) : query.OrderBy(item => item.ReservationId).ThenBy(item => item.Type)
        };

        List<AlertItem> filtered = query.ToList();
        TotalCount = filtered.Count;
        int pageSize = PageSize > 0 ? PageSize : 20;
        int totalPages = (int)Math.Ceiling(TotalCount / (double)pageSize);
        TotalPages = totalPages == 0 ? 1 : totalPages;
        if (CurrentPage < 1)
        {
            CurrentPage = 1;
        }

        if (CurrentPage > TotalPages)
        {
            CurrentPage = TotalPages;
        }

        Items.Clear();
        foreach (AlertItem item in filtered.Skip((CurrentPage - 1) * pageSize).Take(pageSize))
        {
            Items.Add(item);
        }
    }
}
