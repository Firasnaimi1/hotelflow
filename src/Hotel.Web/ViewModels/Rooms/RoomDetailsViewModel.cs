using Hotel.Core.Entities;

namespace Hotel.Web.ViewModels.Rooms;

public sealed class RoomDetailsViewModel
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomTypeName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public int Capacity { get; set; }
    public int Floor { get; set; }
    public IReadOnlyList<RoomTypeImage> Images { get; set; } = Array.Empty<RoomTypeImage>();
}
