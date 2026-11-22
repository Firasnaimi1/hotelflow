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

namespace Hotel.Services.Customers;

public class CustomerService : ICustomerService
{
    public CustomerService()
    {
    }

    public Task<PagedResult<Customer>> GetPagedAsync(CustomerListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Customer> UpdateAsync(Customer customer, CancellationToken ct = default) => throw new NotImplementedException();

    public Task DeleteAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<Customer>> SearchAsync(string text, int max, CancellationToken ct = default) => throw new NotImplementedException();
}
