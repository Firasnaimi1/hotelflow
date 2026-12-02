using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Rooms;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Rooms;

public class RoomService : IRoomService
{
    private readonly AppDbContext _db;
    private readonly ILogger<RoomService> _logger;

    public RoomService(AppDbContext db, ILogger<RoomService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<Room>> GetPagedAsync(RoomListOptions options, CancellationToken ct = default)
    {
        IQueryable<Room> query = _db.Rooms.AsNoTracking();

        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(room => room.Number.ToLower().Contains(normalizedSearch));
        }

        if (options?.RoomTypeId is int roomTypeId)
        {
            query = query.Where(room => room.RoomTypeId == roomTypeId);
        }

        if (options?.Status is RoomStatus status)
        {
            query = query.Where(room => room.Status == status);
        }

        if (options?.Floor is int floor)
        {
            query = query.Where(room => room.Floor == floor);
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<Room> ordered = sortBy switch
        {
            "Number" => descending ? query.OrderByDescending(room => room.Number) : query.OrderBy(room => room.Number),
            "RoomTypeId" => descending ? query.OrderByDescending(room => room.RoomTypeId) : query.OrderBy(room => room.RoomTypeId),
            _ => descending ? query.OrderByDescending(room => room.Id) : query.OrderBy(room => room.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<Room> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Room>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.Rooms.AsNoTracking()
            .Where(room => room.Status == RoomStatus.Available)
            .OrderBy(room => room.Number)
            .ToListAsync(ct);
    }

    public async Task<Room?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(room => room.Id == id, ct);
    }

    public async Task<Room> CreateAsync(Room room, CancellationToken ct = default)
    {
        Validate(room);
        await EnsureNumberAvailableAsync(room.Number, room.Id, ct);

        _db.Rooms.Add(room);
        await _db.SaveChangesAsync(ct);
        return room;
    }

    public async Task<Room> UpdateAsync(Room room, CancellationToken ct = default)
    {
        Room existing = await _db.Rooms.FirstOrDefaultAsync(item => item.Id == room.Id, ct)
            ?? throw new KeyNotFoundException($"Room {room.Id} was not found.");

        Validate(room);
        await EnsureNumberAvailableAsync(room.Number, room.Id, ct);

        existing.Number = room.Number;
        existing.RoomTypeId = room.RoomTypeId;
        existing.Floor = room.Floor;
        existing.Status = room.Status;

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        Room room = await _db.Rooms.FirstOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new KeyNotFoundException($"Room {id} was not found.");

        bool usedByReservation = await _db.Reservations.AnyAsync(reservation => reservation.RoomId == id, ct);
        if (usedByReservation)
        {
            throw new EntityInUseException($"Room {id} is used by at least one reservation.");
        }

        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync(ct);
    }

    private async Task EnsureNumberAvailableAsync(string number, int currentId, CancellationToken ct)
    {
        string normalizedNumber = number.Trim();
        bool exists = await _db.Rooms.AnyAsync(
            room => room.Number == normalizedNumber && room.Id != currentId,
            ct);
        if (exists)
        {
            throw new InvalidOperationException("Room number is already used.");
        }
    }

    private static void Validate(Room room)
    {
        if (string.IsNullOrWhiteSpace(room.Number))
        {
            throw new ArgumentException("Room number is required.", nameof(room));
        }

        room.Number = room.Number.Trim();
    }
}
