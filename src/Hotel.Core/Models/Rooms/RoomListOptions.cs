#nullable enable

using Hotel.Core.Common;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Rooms;

public class RoomListOptions : ListOptions
{
    public int? RoomTypeId { get; set; }
    public RoomStatus? Status { get; set; }
    public int? Floor { get; set; }
}
