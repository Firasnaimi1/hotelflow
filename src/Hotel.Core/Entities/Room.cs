#nullable enable

using Hotel.Core.Enums;

namespace Hotel.Core.Entities;

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public RoomStatus Status { get; set; }
}
