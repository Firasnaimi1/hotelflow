#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Rooms;

namespace Hotel.Core.Abstractions;

public interface IRoomService
{
    Task<PagedResult<Room>> GetPagedAsync(RoomListOptions options, CancellationToken ct = default);
    Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken ct = default);
    Task<Room?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Room> CreateAsync(Room room, CancellationToken ct = default);
    Task<Room> UpdateAsync(Room room, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
