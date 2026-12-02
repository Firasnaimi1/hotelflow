using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Admin.Views.RoomTypes;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Rooms;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Admin.ViewModels.RoomTypes;

public sealed class RoomTypesViewModel : ViewModelBase
{
    private readonly IRoomTypeService _roomTypeService;
    private readonly IDialogService _dialogService;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private RoomType? _selectedItem;
    private int? _capacityFilter;
    private bool _isBusy;
    private string? _errorMessage;

    public RoomTypesViewModel(IRoomTypeService roomTypeService, IDialogService dialogService)
    {
        _roomTypeService = roomTypeService;
        _dialogService = dialogService;
        Items = new ObservableCollection<RoomType>();
        AddCommand = new AsyncRelayCommand(AddAsync);
        EditCommand = new AsyncRelayCommand(EditAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        ManageImagesCommand = new RelayCommand(ManageImages);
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

    public ObservableCollection<RoomType> Items { get; }

    public RoomType? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public int? CapacityFilter
    {
        get => _capacityFilter;
        set
        {
            if (SetProperty(ref _capacityFilter, value))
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

    public ICommand ManageImagesCommand { get; }

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var options = new RoomTypeListOptions
            {
                Search = SearchText,
                SortBy = SortBy,
                SortDescending = SortDescending,
                Page = CurrentPage > 0 ? CurrentPage : 1,
                PageSize = PageSize > 0 ? PageSize : 20
            };

            PagedResult<RoomType> result = await _roomTypeService.GetPagedAsync(options);
            Items.Clear();
            foreach (RoomType roomType in result.Items)
            {
                Items.Add(roomType);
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
        await ShowEditDialogAsync(new RoomTypeEditViewModel(_roomTypeService));
    }

    private async Task EditAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await ShowEditDialogAsync(new RoomTypeEditViewModel(_roomTypeService, SelectedItem));
    }

    private async Task ShowEditDialogAsync(RoomTypeEditViewModel viewModel)
    {
        var dialog = new RoomTypeEditDialog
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

    private void ManageImages()
    {
        if (SelectedItem is null)
        {
            return;
        }

        var viewModel = App.Services.GetRequiredService<RoomTypeImagesViewModel>();
        viewModel.RoomTypeId = SelectedItem.Id;
        var view = new RoomTypeImagesView { DataContext = viewModel };
        var window = new Window
        {
            Title = "Images du type de chambre",
            Width = 920,
            Height = 620,
            Owner = Application.Current.MainWindow,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = view
        };
        window.ShowDialog();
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
            await _roomTypeService.DeleteAsync(SelectedItem.Id);
            SelectedItem = null;
            await LoadAsync();
        }
        catch (EntityInUseException)
        {
            ErrorMessage = "Ce type de chambre est utilisé et ne peut pas être supprimé.";
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Type de chambre introuvable.";
        }
        catch (Exception)
        {
            ErrorMessage = "Une erreur est survenue";
        }
    }
}
