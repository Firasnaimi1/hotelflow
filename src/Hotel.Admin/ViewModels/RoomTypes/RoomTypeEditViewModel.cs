using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;

namespace Hotel.Admin.ViewModels.RoomTypes;

public sealed class RoomTypeEditViewModel : ViewModelBase
{
    private readonly IRoomTypeService _roomTypeService;
    private int _id;
    private string _name = string.Empty;
    private string _description = string.Empty;
    private decimal _pricePerNight;
    private int _capacity;
    private bool _isBusy;
    private string? _errorMessage;

    public RoomTypeEditViewModel(IRoomTypeService roomTypeService, RoomType? roomType = null)
    {
        _roomTypeService = roomTypeService;
        SaveCommand = new AsyncRelayCommand<object?>(SaveAsync);
        CancelCommand = new RelayCommand<object?>(Cancel);
        if (roomType is not null)
        {
            _id = roomType.Id;
            _name = roomType.Label;
            _description = roomType.Description;
            _pricePerNight = roomType.PricePerNight;
            _capacity = roomType.Capacity;
        }
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public decimal PricePerNight
    {
        get => _pricePerNight;
        set => SetProperty(ref _pricePerNight, value);
    }

    public int Capacity
    {
        get => _capacity;
        set => SetProperty(ref _capacity, value);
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

    public ICommand SaveCommand { get; }

    public ICommand CancelCommand { get; }

    private async Task SaveAsync(object? parameter)
    {
        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Le libellé est obligatoire.";
            return;
        }

        if (PricePerNight <= 0)
        {
            ErrorMessage = "Le prix par nuit doit être positif.";
            return;
        }

        if (Capacity <= 0)
        {
            ErrorMessage = "La capacité doit être positive.";
            return;
        }

        IsBusy = true;
        try
        {
            var roomType = new RoomType
            {
                Id = Id,
                Label = Name.Trim(),
                Description = Description.Trim(),
                PricePerNight = PricePerNight,
                Capacity = Capacity
            };

            if (Id == 0)
            {
                await _roomTypeService.CreateAsync(roomType, default);
            }
            else
            {
                await _roomTypeService.UpdateAsync(roomType, default);
            }

            Close(parameter, true);
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Type de chambre introuvable.";
        }
        catch (ArgumentException)
        {
            ErrorMessage = "Le prix par nuit et la capacité doivent être positifs.";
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

    private static void Cancel(object? parameter)
    {
        Close(parameter, false);
    }

    private static void Close(object? parameter, bool result)
    {
        if (parameter is Window window)
        {
            window.DialogResult = result;
            window.Close();
        }
    }
}
