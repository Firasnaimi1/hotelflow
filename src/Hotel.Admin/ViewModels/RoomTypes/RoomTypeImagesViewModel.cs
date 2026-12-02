using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Microsoft.Win32;

namespace Hotel.Admin.ViewModels.RoomTypes;

public sealed class RoomTypeImagesViewModel : ViewModelBase
{
    private readonly IRoomTypeImageService _roomTypeImageService;
    private readonly IDialogService _dialogService;
    private int _roomTypeId;
    private string? _searchText;
    private string _sortBy = "Id";
    private bool _sortDescending;
    private int _currentPage = 1;
    private int _pageSize = 20;
    private int _totalCount;
    private int _totalPages;
    private RoomTypeImage? _selectedItem;
    private string _fileName = string.Empty;
    private string _contentType = string.Empty;
    private byte[]? _imageContent;
    private bool _isBusy;
    private string? _errorMessage;

    public RoomTypeImagesViewModel(IRoomTypeImageService roomTypeImageService, IDialogService dialogService)
    {
        _roomTypeImageService = roomTypeImageService;
        _dialogService = dialogService;
        Items = new ObservableCollection<RoomTypeImage>();
        AddCommand = new AsyncRelayCommand(AddAsync);
        DeleteCommand = new AsyncRelayCommand(DeleteAsync);
        SetMainCommand = new AsyncRelayCommand(SetMainAsync);
        RefreshCommand = new AsyncRelayCommand(LoadAsync);
        SearchCommand = new AsyncRelayCommand(SearchAsync);
        SortCommand = new AsyncRelayCommand<object?>(ApplySortAsync);
        NextPageCommand = new AsyncRelayCommand(GoToNextPageAsync);
        PreviousPageCommand = new AsyncRelayCommand(GoToPreviousPageAsync);
        CancelCommand = new RelayCommand(Cancel);
        BrowseCommand = new RelayCommand(Browse);
    }

    public int RoomTypeId
    {
        get => _roomTypeId;
        set
        {
            if (SetProperty(ref _roomTypeId, value))
            {
                CurrentPage = 1;
                _ = LoadAsync();
            }
        }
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

    public ObservableCollection<RoomTypeImage> Items { get; }

    public RoomTypeImage? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public string FileName
    {
        get => _fileName;
        set => SetProperty(ref _fileName, value);
    }

    public string ContentType
    {
        get => _contentType;
        set => SetProperty(ref _contentType, value);
    }

    public byte[]? ImageContent
    {
        get => _imageContent;
        set => SetProperty(ref _imageContent, value);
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

    public ICommand DeleteCommand { get; }

    public ICommand SetMainCommand { get; }

    public ICommand RefreshCommand { get; }

    public ICommand SearchCommand { get; }

    public ICommand SortCommand { get; }

    public ICommand NextPageCommand { get; }

    public ICommand PreviousPageCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand BrowseCommand { get; }

    public async Task LoadAsync()
    {
        if (RoomTypeId <= 0)
        {
            Items.Clear();
            TotalCount = 0;
            TotalPages = 0;
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            IReadOnlyList<RoomTypeImage> all = await _roomTypeImageService.GetByRoomTypeAsync(RoomTypeId);

            IEnumerable<RoomTypeImage> query = all;
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string normalizedSearch = SearchText.Trim().ToLowerInvariant();
                query = query.Where(image => image.FileName.ToLower().Contains(normalizedSearch)
                    || image.ContentType.ToLower().Contains(normalizedSearch));
            }

            query = SortBy switch
            {
                "FileName" => SortDescending
                    ? query.OrderByDescending(image => image.FileName)
                    : query.OrderBy(image => image.FileName),
                _ => SortDescending
                    ? query.OrderByDescending(image => image.Id)
                    : query.OrderBy(image => image.Id)
            };

            List<RoomTypeImage> filtered = query.ToList();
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
            foreach (RoomTypeImage image in filtered.Skip((CurrentPage - 1) * pageSize).Take(pageSize))
            {
                Items.Add(image);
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

    private async Task AddAsync()
    {
        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(FileName))
        {
            ErrorMessage = "Le nom du fichier est obligatoire.";
            return;
        }

        if (string.IsNullOrWhiteSpace(ContentType))
        {
            ErrorMessage = "Le type de contenu est obligatoire.";
            return;
        }

        if (ImageContent is null || ImageContent.Length == 0)
        {
            ErrorMessage = "Veuillez sélectionner une image.";
            return;
        }

        IsBusy = true;
        try
        {
            await _roomTypeImageService.AddAsync(RoomTypeId, FileName.Trim(), ContentType.Trim(), ImageContent, false, default);
            ClearForm();
            await LoadAsync();
        }
        catch (ArgumentException)
        {
            ErrorMessage = "Le contenu de l'image est invalide.";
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
            await _roomTypeImageService.DeleteAsync(SelectedItem.Id);
            SelectedItem = null;
            await LoadAsync();
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Image introuvable.";
        }
        catch (Exception)
        {
            ErrorMessage = "Une erreur est survenue";
        }
    }

    private async Task SetMainAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await _roomTypeImageService.SetMainAsync(SelectedItem.Id);
            await LoadAsync();
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Image introuvable.";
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

    private void Cancel()
    {
        ErrorMessage = null;
        ClearForm();
    }

    private void ClearForm()
    {
        FileName = string.Empty;
        ContentType = string.Empty;
        ImageContent = null;
    }

    private void Browse()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Sélectionner une image",
            Filter = "Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        string path = dialog.FileName;
        FileName = Path.GetFileName(path);
        ContentType = GetContentType(Path.GetExtension(path));
        ImageContent = File.ReadAllBytes(path);
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            _ => "image/png"
        };
    }
}
