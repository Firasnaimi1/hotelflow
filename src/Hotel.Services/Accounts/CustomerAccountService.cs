using Hotel.Core.Abstractions;
using Hotel.Core.Common;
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

namespace Hotel.Services.Accounts;

public class CustomerAccountService : ICustomerAccountService
{
    public CustomerAccountService()
    {
    }

    public Task<RegisterResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<CustomerProfile?> GetProfileAsync(string identityUserId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task UpdateProfileAsync(string identityUserId, UpdateProfileRequest request, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<int?> GetCustomerIdAsync(string identityUserId, CancellationToken ct = default) => throw new NotImplementedException();
}
