using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.Views.Rooms;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Rooms;

namespace Hotel.Admin.ViewModels.Rooms;

public sealed class RoomsViewModel : ViewModelBase
{
    private readonly IRoomService _roomService;
    private readonly IRoomTypeService _roomTypeService;
    private readonly IDialogService _dialogService;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private Room? _selectedItem;
    private int? _roomTypeIdFilter;
    private bool _isBusy;
    private string? _errorMessage;

    public RoomsViewModel(IRoomService roomService, IRoomTypeService roomTypeService, IDialogService dialogService)
    {
        _roomService = roomService;
        _roomTypeService = roomTypeService;
        _dialogService = dialogService;
        Items = new ObservableCollection<Room>();
        RoomTypes = new ObservableCollection<RoomType>();
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand(EditAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        _ = LoadRoomTypesAsync();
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

    public ObservableCollection<Room> Items { get; }

    public ObservableCollection<RoomType> RoomTypes { get; }

    public Room? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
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

    public ICommand AddCommand { get; }

    public ICommand EditCommand { get; }

    public ICommand DeleteCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand SortCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var options = new RoomListOptions
            {
                Search = SearchText,
                RoomTypeId = RoomTypeIdFilter,
                SortBy = SortBy,
                SortDescending = SortDescending,
                Page = CurrentPage > 0 ? CurrentPage : 1,
                PageSize = PageSize > 0 ? PageSize : 20
            };

            PagedResult<Room> result = await _roomService.GetPagedAsync(options);
            Items.Clear();
            foreach (Room room in result.Items)
            {
                Items.Add(room);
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
        await ShowEditDialogAsync(new RoomEditViewModel(_roomService, _roomTypeService));
    }

    private async Task EditAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await ShowEditDialogAsync(new RoomEditViewModel(_roomService, _roomTypeService, SelectedItem));
    }

    private async Task ShowEditDialogAsync(RoomEditViewModel viewModel)
    {
        var dialog = new RoomEditDialog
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
            await _roomService.DeleteAsync(SelectedItem.Id);
            SelectedItem = null;
            await LoadAsync();
        }
        catch (EntityInUseException)
        {
            ErrorMessage = "Cette chambre est utilisée par une réservation et ne peut pas être supprimée.";
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Chambre introuvable.";
        }
        catch (Exception)
        {
            ErrorMessage = "Une erreur est survenue";
        }
    }
}
