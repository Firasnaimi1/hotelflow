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

namespace Hotel.Services.Users;

public class UserService : IUserService
{
    public UserService()
    {
    }

    public Task<PagedResult<AppUser>> GetPagedAsync(UserListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<AppUser> CreateAsync(AppUser user, string plainPassword, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<AppUser> UpdateAsync(AppUser user, string? newPlainPassword, CancellationToken ct = default) => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken ct = default) => throw new NotImplementedException();
}
