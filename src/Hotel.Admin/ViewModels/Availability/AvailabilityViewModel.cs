using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Models.Rooms;

namespace Hotel.Admin.ViewModels.Availability;

public sealed class AvailabilityViewModel : ViewModelBase
{
    private readonly IAvailabilityService _availabilityService;
    private readonly IRoomTypeService _roomTypeService;
    private string? _searchText;
    private string _sortBy = "RoomNumber";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private RoomAvailabilityItem? _selectedItem;
    private DateTime? _checkIn;
    private DateTime? _checkOut;
    private int? _roomTypeIdFilter;
    private bool _isBusy;
    private string? _errorMessage;

    public AvailabilityViewModel(IAvailabilityService availabilityService, IRoomTypeService roomTypeService)
    {
        _availabilityService = availabilityService;
        _roomTypeService = roomTypeService;
        _checkIn = DateTime.Today;
        _checkOut = DateTime.Today.AddDays(1);
        Items = new ObservableCollection<RoomAvailabilityItem>();
        RoomTypes = new ObservableCollection<RoomType>();
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        BookCommand = new RelayCommand(Book);
        _ = LoadRoomTypesAsync();
        _ = LoadAsync();
    }

    public event Action<int>? RequestBooking;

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

    public ObservableCollection<RoomAvailabilityItem> Items { get; }

    public ObservableCollection<RoomType> RoomTypes { get; }

    public RoomAvailabilityItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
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

    public int? RoomTypeIdFilter
    {
        get => _roomTypeIdFilter;
        set
        {
            if (SetProperty(ref _roomTypeIdFilter, value))
            {
                CurrentPage = 1;
                _ = LoadAsync();
            }
        }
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

    public ICommand SortCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand BookCommand { get; }

    public async Task LoadAsync()
    {
        if (IsBusy)
        {
            return;
        }

        if (CheckIn is null || CheckOut is null)
        {
            ErrorMessage = "Veuillez saisir les dates d'arrivǸe et de dǸpart.";
            return;
        }

        if (CheckOut.Value.Date <= CheckIn.Value.Date)
        {
            ErrorMessage = "La date de dǸpart doit Ǧtre postǸrieure �� la date d'arrivǸe.";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            DateOnly from = DateOnly.FromDateTime(CheckIn.Value.Date);
            DateOnly to = DateOnly.FromDateTime(CheckOut.Value.Date);
            IReadOnlyList<RoomAvailabilityItem> all = await _availabilityService.GetAvailabilityAsync(from, to, RoomTypeIdFilter);

            IEnumerable<RoomAvailabilityItem> query = all;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string normalizedSearch = SearchText.Trim().ToLowerInvariant();
                query = query.Where(item => item.Room.Number.ToLower().Contains(normalizedSearch));
            }

            query = SortBy switch
            {
                "IsAvailable" => SortDescending
                    ? query.OrderByDescending(item => item.IsAvailable).ThenBy(item => item.Room.Number)
                    : query.OrderBy(item => item.IsAvailable).ThenBy(item => item.Room.Number),
                _ => SortDescending
                    ? query.OrderByDescending(item => item.Room.Number)
                    : query.OrderBy(item => item.Room.Number)
            };

            List<RoomAvailabilityItem> filtered = query.ToList();
            TotalCount = filtered.Count;
            int pageSize = PageSize > 0 ? PageSize : 20;
            TotalPages = TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)pageSize);
            if (TotalPages == 0)
            {
                CurrentPage = 1;
            }
            else if (CurrentPage > TotalPages)
            {
                CurrentPage = TotalPages;
            }

            Items.Clear();
            foreach (RoomAvailabilityItem item in filtered.Skip((CurrentPage - 1) * pageSize).Take(pageSize))
            {
                Items.Add(item);
            }
        }
        catch (ArgumentException)
        {
            ErrorMessage = "La date de départ doit être postérieure à la date d'arrivée.";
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

    private async Task LoadRoomTypesAsync()
    {
        try
        {
            IReadOnlyList<RoomType> roomTypes = await _roomTypeService.GetAllAsync();
            RoomTypes.Clear();
            foreach (RoomType roomType in roomTypes)
            {
                RoomTypes.Add(roomType);
            }
        }
        catch (Exception)
        {
            ErrorMessage = "Une erreur est survenue";
        }
    }

    private async Task SearchAsync()
    {
        CurrentPage = 1;
        await LoadAsync();
    }

    private async Task ApplySortAsync(object? parameter)
    {
        string column = parameter?.ToString() ?? "RoomNumber";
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

    private void Book()
    {
        if (SelectedItem is null || !SelectedItem.IsAvailable)
        {
            return;
        }

        RequestBooking?.Invoke(SelectedItem.Room.Id);
    }
}
