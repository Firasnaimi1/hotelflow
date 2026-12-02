using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Rooms;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Rooms;

public class RoomTypeService : IRoomTypeService
{
    private readonly AppDbContext _db;
    private readonly ILogger<RoomTypeService> _logger;

    public RoomTypeService(AppDbContext db, ILogger<RoomTypeService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<RoomType>> GetPagedAsync(RoomTypeListOptions options, CancellationToken ct = default)
    {
        IQueryable<RoomType> query = _db.RoomTypes.AsNoTracking();
        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(roomType => roomType.Label.ToLower().Contains(normalizedSearch)
                || roomType.Description.ToLower().Contains(normalizedSearch));
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<RoomType> ordered = sortBy switch
        {
            "Label" or "Name" => descending ? query.OrderByDescending(roomType => roomType.Label) : query.OrderBy(roomType => roomType.Label),
            "PricePerNight" => descending ? query.OrderByDescending(roomType => (double)roomType.PricePerNight) : query.OrderBy(roomType => (double)roomType.PricePerNight),
            _ => descending ? query.OrderByDescending(roomType => roomType.Id) : query.OrderBy(roomType => roomType.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<RoomType> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<RoomType>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<RoomType>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.RoomTypes.AsNoTracking().OrderBy(roomType => roomType.Id).ToListAsync(ct);
    }

    public async Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.RoomTypes.AsNoTracking().FirstOrDefaultAsync(roomType => roomType.Id == id, ct);
    }

    public async Task<RoomType> CreateAsync(RoomType roomType, CancellationToken ct = default)
    {
        Validate(roomType);
        _db.RoomTypes.Add(roomType);
        await _db.SaveChangesAsync(ct);
        return roomType;
    }

    public async Task<RoomType> UpdateAsync(RoomType roomType, CancellationToken ct = default)
    {
        RoomType existing = await _db.RoomTypes.FirstOrDefaultAsync(item => item.Id == roomType.Id, ct)
            ?? throw new KeyNotFoundException($"Room type {roomType.Id} was not found.");

        Validate(roomType);

        existing.Label = roomType.Label;
        existing.Description = roomType.Description;
        existing.Capacity = roomType.Capacity;
        existing.PricePerNight = roomType.PricePerNight;

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        RoomType roomType = await _db.RoomTypes.FirstOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new KeyNotFoundException($"Room type {id} was not found.");

        bool usedByRoom = await _db.Rooms.AnyAsync(room => room.RoomTypeId == id, ct);
        if (usedByRoom)
        {
            throw new EntityInUseException($"Room type {id} is used by at least one room or reservation.");
        }

        _db.RoomTypes.Remove(roomType);
        await _db.SaveChangesAsync(ct);
    }

    private static void Validate(RoomType roomType)
    {
        if (string.IsNullOrWhiteSpace(roomType.Label))
        {
            throw new ArgumentException("Label is required.", nameof(roomType));
        }

        if (roomType.PricePerNight <= 0)
        {
            throw new ArgumentException("Price per night must be greater than zero.", nameof(roomType));
        }

        if (roomType.Capacity <= 0)
        {
            throw new ArgumentException("Capacity must be greater than zero.", nameof(roomType));
        }
    }
}
