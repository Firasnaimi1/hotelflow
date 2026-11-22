#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Entities;
using Hotel.Core.Models.Rooms;

namespace Hotel.Core.Abstractions;

public interface IAvailabilityService
{
    Task<bool> IsRoomAvailableAsync(int roomId, DateOnly checkIn, DateOnly checkOut, int? excludeReservationId = null, CancellationToken ct = default);
    Task<IReadOnlyList<Room>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, CancellationToken ct = default);
    Task<IReadOnlyList<RoomAvailabilityItem>> GetAvailabilityAsync(DateOnly from, DateOnly to, int? roomTypeId = null, CancellationToken ct = default);
}
