#nullable enable

using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Models.Accounts;

namespace Hotel.Core.Abstractions;

public interface ICustomerAccountService
{
    Task<RegisterResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<CustomerProfile?> GetProfileAsync(string identityUserId, CancellationToken ct = default);
    Task UpdateProfileAsync(string identityUserId, UpdateProfileRequest request, CancellationToken ct = default);
    Task<int?> GetCustomerIdAsync(string identityUserId, CancellationToken ct = default);
}
