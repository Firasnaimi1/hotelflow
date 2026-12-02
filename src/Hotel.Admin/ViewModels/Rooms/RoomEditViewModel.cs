using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Infrastructure;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;

namespace Hotel.Admin.ViewModels.Rooms;

public sealed class RoomEditViewModel : ViewModelBase
{
    private readonly IRoomService _roomService;
    private readonly IRoomTypeService _roomTypeService;
    private int _id;
    private string _number = string.Empty;
    private int _roomTypeId;
    private int _floor;
    private bool _isActive = true;
    private bool _isBusy;
    private string? _errorMessage;

    public RoomEditViewModel(IRoomService roomService, IRoomTypeService roomTypeService, Room? room = null)
    {
        _roomService = roomService;
        _roomTypeService = roomTypeService;
        RoomTypes = new ObservableCollection<RoomType>();
        SaveCommand = new AsyncRelayCommand<object?>(SaveAsync);
        CancelCommand = new RelayCommand<object?>(Cancel);
        if (room is not null)
        {
            _id = room.Id;
            _number = room.Number;
            _roomTypeId = room.RoomTypeId;
            _floor = room.Floor;
            _isActive = room.Status == RoomStatus.Available;
        }

        _ = LoadRoomTypesAsync();
    }

    public int Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Number
    {
        get => _number;
        set => SetProperty(ref _number, value);
    }

    public int RoomTypeId
    {
        get => _roomTypeId;
        set => SetProperty(ref _roomTypeId, value);
    }

    public int Floor
    {
        get => _floor;
        set => SetProperty(ref _floor, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public ObservableCollection<RoomType> RoomTypes { get; }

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

    private async Task SaveAsync(object? parameter)
    {
        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(Number))
        {
            ErrorMessage = "Le numéro est obligatoire.";
            return;
        }

        if (RoomTypeId <= 0)
        {
            ErrorMessage = "Le type de chambre est obligatoire.";
            return;
        }

        IsBusy = true;
        try
        {
            var room = new Room
            {
                Id = Id,
                Number = Number.Trim(),
                RoomTypeId = RoomTypeId,
                Floor = Floor,
                Status = IsActive ? RoomStatus.Available : RoomStatus.OutOfService
            };

            if (Id == 0)
            {
                await _roomService.CreateAsync(room, default);
            }
            else
            {
                await _roomService.UpdateAsync(room, default);
            }

            Close(parameter, true);
        }
        catch (InvalidOperationException)
        {
            ErrorMessage = "Ce numéro de chambre est déjà utilisé.";
        }
        catch (KeyNotFoundException)
        {
            ErrorMessage = "Chambre introuvable.";
        }
        catch (ArgumentException)
        {
            ErrorMessage = "Le numéro de chambre est obligatoire.";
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
