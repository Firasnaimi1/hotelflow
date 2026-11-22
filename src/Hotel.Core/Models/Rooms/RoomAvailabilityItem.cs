#nullable enable

using Hotel.Core.Entities;

namespace Hotel.Core.Models.Rooms;

public class RoomAvailabilityItem
{
    public Room Room { get; set; } = new Room();
    public bool IsAvailable { get; set; }
    public int? ConflictingReservationId { get; set; }
}
