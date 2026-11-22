#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Entities;

namespace Hotel.Core.Abstractions;

public interface IRoomTypeImageService
{
    Task<IReadOnlyList<RoomTypeImage>> GetByRoomTypeAsync(int roomTypeId, CancellationToken ct = default);
    Task<RoomTypeImage> AddAsync(int roomTypeId, string fileName, string contentType, byte[] content, bool isMain, CancellationToken ct = default);
    Task SetMainAsync(int imageId, CancellationToken ct = default);
    Task DeleteAsync(int imageId, CancellationToken ct = default);
    Task<RoomTypeImage?> GetByIdAsync(int imageId, CancellationToken ct = default);
}
