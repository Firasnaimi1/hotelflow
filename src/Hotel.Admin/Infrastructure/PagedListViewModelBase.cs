using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Core.Common;

namespace Hotel.Admin.Infrastructure;

public abstract class PagedListViewModelBase<TItem, TOptions> : ViewModelBase
    where TOptions : ListOptions, new()
{
    private string? _searchText;
    private string? _sortBy;
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private TItem? _selectedItem;
    private bool _isBusy;
    private string? _errorMessage;

    protected PagedListViewModelBase()
    {
        Items = new ObservableCollection<TItem>();
        SearchCommand = new AsyncRelayCommand(LoadAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
    }

    public string? SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    public string? SortBy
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

    public ObservableCollection<TItem> Items { get; }

    public TItem? SelectedItem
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

    public ICommand SearchCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand SortCommand { get; }

    public abstract Task<PagedResult<TItem>> LoadPageAsync(TOptions options, CancellationToken ct = default);

    public virtual TOptions BuildOptions()
    {
        return new TOptions
        {
            Search = SearchText,
            SortBy = SortBy,
            SortDescending = SortDescending,
            Page = CurrentPage,
            PageSize = PageSize
        };
    }

    protected virtual void OnLoaded(PagedResult<TItem> result)
    {
    }

    private async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            PagedResult<TItem> result = await LoadPageAsync(BuildOptions());
            Items.Clear();
            foreach (TItem item in result.Items)
            {
                Items.Add(item);
            }
            TotalCount = result.TotalCount;
            TotalPages = result.TotalPages;
            OnLoaded(result);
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

    private async Task ApplySortAsync(object? parameter)
    {
        string column = parameter?.ToString() ?? "Id";
        SortDescending = SortBy == column && !SortDescending;
        SortBy = column;
        CurrentPage = 1;
        await LoadAsync();
    }
}
