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

        IEnumerable<RoomCardViewModel> roomCards = availableRooms.Select(room =>
        {
            roomTypesById.TryGetValue(room.RoomTypeId, out RoomType? roomType);
            return new RoomCardViewModel
            {
                RoomId = room.Id,
                RoomNumber = room.Number,
                RoomTypeName = roomType?.Label ?? string.Empty,
                PricePerNight = roomType?.PricePerNight ?? 0m,
                Capacity = roomType?.Capacity ?? 0,
                IsAvailable = true
            };
        });

        string sortBy = model.SortBy ?? string.Empty;
        roomCards = sortBy switch
        {
            "Number" => model.Desc ? roomCards.OrderByDescending(room => room.RoomNumber) : roomCards.OrderBy(room => room.RoomNumber),
            "PricePerNight" => model.Desc ? roomCards.OrderByDescending(room => room.PricePerNight) : roomCards.OrderBy(room => room.PricePerNight),
            _ => model.Desc ? roomCards.OrderByDescending(room => room.RoomId) : roomCards.OrderBy(room => room.RoomId)
        };

        List<RoomCardViewModel> sortedRooms = roomCards.ToList();
        int pageSize = 9;
        int page = model.Page > 0 ? model.Page : 1;
        int totalCount = sortedRooms.Count;
        int totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages == 0)
        {
            totalPages = 0;
            page = 1;
        }
        else if (page > totalPages)
        {
            page = totalPages;
        }

        List<RoomCardViewModel> pagedRooms = sortedRooms.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        Dictionary<int, int> mainImageIds = new();
        foreach (RoomCardViewModel room in pagedRooms)
        {
            if (!roomTypesById.TryGetValue(availableRooms.First(item => item.Id == room.RoomId).RoomTypeId, out RoomType? roomType))
            {
                continue;
            }

            if (mainImageIds.ContainsKey(roomType.Id))
            {
                room.ImageUrl = "/Rooms/Image/" + mainImageIds[roomType.Id];
                continue;
            }

            IReadOnlyList<RoomTypeImage> images = await _roomTypeImageService.GetByRoomTypeAsync(roomType.Id, ct);
            RoomTypeImage? mainImage = images.FirstOrDefault(image => image.IsMain) ?? images.FirstOrDefault();
            if (mainImage is not null)
            {
                mainImageIds[roomType.Id] = mainImage.Id;
                room.ImageUrl = "/Rooms/Image/" + mainImage.Id;
            }
        }

        model.CheckIn = checkIn;
        model.CheckOut = checkOut;
        model.Page = page;
        model.TotalCount = totalCount;
        model.TotalPages = totalPages;
        model.RoomTypes = roomTypes;
        model.Rooms = pagedRooms;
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
