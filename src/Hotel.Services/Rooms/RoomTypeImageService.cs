using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Rooms;

public class RoomTypeImageService : IRoomTypeImageService
{
    private readonly AppDbContext _db;
    private readonly ILogger<RoomTypeImageService> _logger;

    public RoomTypeImageService(AppDbContext db, ILogger<RoomTypeImageService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RoomTypeImage>> GetByRoomTypeAsync(int roomTypeId, CancellationToken ct = default)
    {
        return await _db.RoomTypeImages.AsNoTracking()
            .Where(image => image.RoomTypeId == roomTypeId)
            .OrderBy(image => image.Id)
            .ToListAsync(ct);
    }

    public async Task<RoomTypeImage> AddAsync(int roomTypeId, string fileName, string contentType, byte[] content, bool isMain, CancellationToken ct = default)
    {
        if (content is null || content.Length == 0)
        {
            throw new ArgumentException("Image content must not be empty.", nameof(content));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("Content type must not be empty.", nameof(contentType));
        }

        if (isMain)
        {
            List<RoomTypeImage> existing = await _db.RoomTypeImages
                .Where(image => image.RoomTypeId == roomTypeId && image.IsMain)
                .ToListAsync(ct);
            foreach (RoomTypeImage image in existing)
            {
                image.IsMain = false;
            }
        }

        var roomTypeImage = new RoomTypeImage
        {
            RoomTypeId = roomTypeId,
            FileName = fileName,
            ContentType = contentType,
            Content = content,
            IsMain = isMain,
            CreatedAt = DateTime.UtcNow
        };

        _db.RoomTypeImages.Add(roomTypeImage);
        await _db.SaveChangesAsync(ct);
        return roomTypeImage;
    }

    public async Task SetMainAsync(int imageId, CancellationToken ct = default)
    {
        RoomTypeImage image = await _db.RoomTypeImages.FirstOrDefaultAsync(item => item.Id == imageId, ct)
            ?? throw new KeyNotFoundException($"Image {imageId} was not found.");

        List<RoomTypeImage> siblings = await _db.RoomTypeImages
            .Where(item => item.RoomTypeId == image.RoomTypeId)
            .ToListAsync(ct);

        foreach (RoomTypeImage sibling in siblings)
        {
            sibling.IsMain = sibling.Id == imageId;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int imageId, CancellationToken ct = default)
    {
        RoomTypeImage image = await _db.RoomTypeImages.FirstOrDefaultAsync(item => item.Id == imageId, ct)
            ?? throw new KeyNotFoundException($"Image {imageId} was not found.");

        _db.RoomTypeImages.Remove(image);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<RoomTypeImage?> GetByIdAsync(int imageId, CancellationToken ct = default)
    {
        return await _db.RoomTypeImages.AsNoTracking().FirstOrDefaultAsync(image => image.Id == imageId, ct);
    }
}
