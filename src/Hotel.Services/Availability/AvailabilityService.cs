using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Accounts;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Auth;
using Hotel.Core.Models.Customers;
using Hotel.Core.Models.Dashboard;
using Hotel.Core.Models.Email;
using Hotel.Core.Models.ImportExport;
using Hotel.Core.Models.Payments;
using Hotel.Core.Models.Reservations;
using Hotel.Core.Models.Rooms;
using Hotel.Core.Models.Settings;
using Hotel.Core.Models.Users;

namespace Hotel.Services.Availability;

public class AvailabilityService : IAvailabilityService
{
    public AvailabilityService()
    {
    }

    public Task<bool> IsRoomAvailableAsync(int roomId, DateOnly checkIn, DateOnly checkOut, int? excludeReservationId = null, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<Room>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<RoomAvailabilityItem>> GetAvailabilityAsync(DateOnly from, DateOnly to, int? roomTypeId = null, CancellationToken ct = default) => throw new NotImplementedException();
}
