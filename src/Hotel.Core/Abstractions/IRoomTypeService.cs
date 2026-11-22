#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Rooms;

namespace Hotel.Core.Abstractions;

public interface IRoomTypeService
{
    Task<PagedResult<RoomType>> GetPagedAsync(RoomTypeListOptions options, CancellationToken ct = default);
    Task<IReadOnlyList<RoomType>> GetAllAsync(CancellationToken ct = default);
    Task<RoomType?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RoomType> CreateAsync(RoomType roomType, CancellationToken ct = default);
    Task<RoomType> UpdateAsync(RoomType roomType, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
