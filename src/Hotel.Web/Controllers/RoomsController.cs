using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Web.ViewModels.Rooms;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

public sealed class RoomsController : Controller
{
    private readonly IRoomService _roomService;
    private readonly IRoomTypeService _roomTypeService;
    private readonly IRoomTypeImageService _roomTypeImageService;
    private readonly IAvailabilityService _availabilityService;

    public RoomsController(
        IRoomService roomService,
        IRoomTypeService roomTypeService,
        IRoomTypeImageService roomTypeImageService,
        IAvailabilityService availabilityService)
    {
        _roomService = roomService;
        _roomTypeService = roomTypeService;
        _roomTypeImageService = roomTypeImageService;
        _availabilityService = availabilityService;
    }

    public async Task<IActionResult> Index(RoomSearchViewModel model)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        DateOnly today = DateOnly.FromDateTime(DateTime.Today);
        DateOnly checkIn = model.CheckIn ?? today;
        DateOnly checkOut = model.CheckOut ?? today.AddDays(1);

        IReadOnlyList<RoomType> roomTypes = await _roomTypeService.GetAllAsync(ct);
        IReadOnlyList<Room> availableRooms = await _availabilityService.GetAvailableRoomsAsync(checkIn, checkOut, model.RoomTypeId, ct);
        Dictionary<int, RoomType> roomTypesById = roomTypes.ToDictionary(roomType => roomType.Id);

        Dictionary<int, int> mainImageIds = new();
        foreach (RoomType roomType in roomTypes)
        {
            IReadOnlyList<RoomTypeImage> images = await _roomTypeImageService.GetByRoomTypeAsync(roomType.Id, ct);
            RoomTypeImage? mainImage = images.FirstOrDefault(image => image.IsMain) ?? images.FirstOrDefault();
            if (mainImage is not null)
            {
                mainImageIds[roomType.Id] = mainImage.Id;
            }
        }

        model.RoomTypes = roomTypes;
        model.Rooms = availableRooms.Select(room =>
        {
            roomTypesById.TryGetValue(room.RoomTypeId, out RoomType? roomType);
            string imageUrl = mainImageIds.TryGetValue(room.RoomTypeId, out int imageId)
                ? "/Rooms/Image/" + imageId
                : string.Empty;
            return new RoomCardViewModel
            {
                RoomId = room.Id,
                RoomNumber = room.Number,
                RoomTypeName = roomType?.Label ?? string.Empty,
                PricePerNight = roomType?.PricePerNight ?? 0m,
                Capacity = roomType?.Capacity ?? 0,
                ImageUrl = imageUrl,
                IsAvailable = true
            };
        }).ToList();
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        Room? room = await _roomService.GetByIdAsync(id, ct);
        if (room is null)
        {
            return NotFound();
        }

        RoomType? roomType = await _roomTypeService.GetByIdAsync(room.RoomTypeId, ct);
        IReadOnlyList<RoomTypeImage> images = await _roomTypeImageService.GetByRoomTypeAsync(room.RoomTypeId, ct);

        RoomDetailsViewModel model = new()
        {
            RoomId = room.Id,
            RoomNumber = room.Number,
            RoomTypeName = roomType?.Label ?? string.Empty,
            Description = roomType?.Description ?? string.Empty,
            PricePerNight = roomType?.PricePerNight ?? 0m,
            Capacity = roomType?.Capacity ?? 0,
            Floor = room.Floor,
            Images = images
        };
        return View(model);
    }

    public async Task<IActionResult> Image(int imageId)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        RoomTypeImage? image = await _roomTypeImageService.GetByIdAsync(imageId, ct);
        if (image is null)
        {
            return NotFound();
        }

        return File(image.Content, image.ContentType);
    }
}
