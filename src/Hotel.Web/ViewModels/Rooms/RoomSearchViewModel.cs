using Hotel.Core.Entities;

namespace Hotel.Web.ViewModels.Rooms;

public sealed class RoomSearchViewModel
{
    public DateOnly? CheckIn { get; set; }
    public DateOnly? CheckOut { get; set; }
    public int? RoomTypeId { get; set; }
    public IReadOnlyList<RoomCardViewModel> Rooms { get; set; } = Array.Empty<RoomCardViewModel>();
    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();
}
