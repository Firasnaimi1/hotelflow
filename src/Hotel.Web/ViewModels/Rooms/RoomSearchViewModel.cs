using Hotel.Core.Entities;

namespace Hotel.Web.ViewModels.Rooms;

public sealed class RoomSearchViewModel
{
    public DateOnly? CheckIn { get; set; }
    public DateOnly? CheckOut { get; set; }
    public int? RoomTypeId { get; set; }
    public string? SortBy { get; set; }
    public bool Desc { get; set; }
    public int Page { get; set; } = 1;
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public IReadOnlyList<RoomCardViewModel> Rooms { get; set; } = Array.Empty<RoomCardViewModel>();
    public IReadOnlyList<RoomType> RoomTypes { get; set; } = Array.Empty<RoomType>();
}
