#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Customers;

namespace Hotel.Core.Abstractions;

public interface ICustomerService
{
    Task<PagedResult<Customer>> GetPagedAsync(CustomerListOptions options, CancellationToken ct = default);
    Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default);
    Task<Customer> UpdateAsync(Customer customer, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> SearchAsync(string text, int max, CancellationToken ct = default);
}
