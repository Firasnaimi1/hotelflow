#nullable enable

using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Users;

namespace Hotel.Core.Abstractions;

public interface IUserService
{
    Task<PagedResult<AppUser>> GetPagedAsync(UserListOptions options, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<AppUser> CreateAsync(AppUser user, string plainPassword, CancellationToken ct = default);
    Task<AppUser> UpdateAsync(AppUser user, string? newPlainPassword, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken ct = default);
}
