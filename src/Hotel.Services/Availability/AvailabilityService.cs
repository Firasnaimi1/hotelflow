using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Rooms;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Availability;

public class AvailabilityService : IAvailabilityService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AvailabilityService> _logger;

    public AvailabilityService(AppDbContext db, ILogger<AvailabilityService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<bool> IsRoomAvailableAsync(int roomId, DateOnly checkIn, DateOnly checkOut, int? excludeReservationId = null, CancellationToken ct = default)
    {
        EnsureValidRange(checkIn, checkOut);

        Room? room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(item => item.Id == roomId, ct);
        if (room is null || room.Status != RoomStatus.Available)
        {
            return false;
        }

        bool hasOverlap = await _db.Reservations.AnyAsync(
            reservation => reservation.RoomId == roomId
                && reservation.Status != ReservationStatus.Cancelled
                && reservation.CheckIn < checkOut
                && reservation.CheckOut > checkIn
                && (excludeReservationId == null || reservation.Id != excludeReservationId),
            ct);

        return !hasOverlap;
    }

    public async Task<IReadOnlyList<Room>> GetAvailableRoomsAsync(DateOnly checkIn, DateOnly checkOut, int? roomTypeId = null, CancellationToken ct = default)
    {
        EnsureValidRange(checkIn, checkOut);

        IQueryable<Room> query = _db.Rooms.AsNoTracking()
            .Where(room => room.Status == RoomStatus.Available);

        if (roomTypeId is int typeId)
        {
            query = query.Where(room => room.RoomTypeId == typeId);
        }

        query = query.Where(room => !_db.Reservations.Any(
            reservation => reservation.RoomId == room.Id
                && reservation.Status != ReservationStatus.Cancelled
                && reservation.CheckIn < checkOut
                && reservation.CheckOut > checkIn));

        return await query.OrderBy(room => room.Number).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RoomAvailabilityItem>> GetAvailabilityAsync(DateOnly from, DateOnly to, int? roomTypeId = null, CancellationToken ct = default)
    {
        EnsureValidRange(from, to);

        IQueryable<Room> roomsQuery = _db.Rooms.AsNoTracking();
        if (roomTypeId is int typeId)
        {
            roomsQuery = roomsQuery.Where(room => room.RoomTypeId == typeId);
        }

        List<Room> rooms = await roomsQuery.OrderBy(room => room.Number).ToListAsync(ct);
        if (rooms.Count == 0)
        {
            return Array.Empty<RoomAvailabilityItem>();
        }

        List<int> roomIds = rooms.Select(room => room.Id).ToList();
        var conflicts = await _db.Reservations.AsNoTracking()
            .Where(reservation => roomIds.Contains(reservation.RoomId)
                && reservation.Status != ReservationStatus.Cancelled
                && reservation.CheckIn < to
                && reservation.CheckOut > from)
            .Select(reservation => new { reservation.RoomId, reservation.Id })
            .ToListAsync(ct);

        Dictionary<int, int> conflictByRoom = conflicts
            .GroupBy(item => item.RoomId)
            .ToDictionary(group => group.Key, group => group.First().Id);

        var slots = new List<RoomAvailabilityItem>(rooms.Count);
        foreach (Room room in rooms)
        {
            conflictByRoom.TryGetValue(room.Id, out int conflictingReservationId);
            bool isAvailable = room.Status == RoomStatus.Available
                && !conflictByRoom.ContainsKey(room.Id);
            slots.Add(new RoomAvailabilityItem
            {
                Room = room,
                IsAvailable = isAvailable,
                ConflictingReservationId = conflictByRoom.ContainsKey(room.Id) ? conflictingReservationId : null
            });
        }

        return slots;
    }

    private static void EnsureValidRange(DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn)
        {
            throw new ArgumentException("Check-out must be after check-in.");
        }
    }
}
