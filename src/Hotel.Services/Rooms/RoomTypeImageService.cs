using Hotel.Core.Abstractions;
using Hotel.Core.Entities;

namespace Hotel.Services.Rooms;

public class RoomTypeImageService : IRoomTypeImageService
{
    public RoomTypeImageService()
    {
    }

    public Task<IReadOnlyList<RoomTypeImage>> GetByRoomTypeAsync(int roomTypeId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<RoomTypeImage> AddAsync(int roomTypeId, string fileName, string contentType, byte[] content, bool isMain, CancellationToken ct = default) => throw new NotImplementedException();

    public Task SetMainAsync(int imageId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task DeleteAsync(int imageId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<RoomTypeImage?> GetByIdAsync(int imageId, CancellationToken ct = default) => throw new NotImplementedException();
}
