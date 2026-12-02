using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Customers;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Customers;

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _db;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(AppDbContext db, ILogger<CustomerService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<Customer>> GetPagedAsync(CustomerListOptions options, CancellationToken ct = default)
    {
        IQueryable<Customer> query = _db.Customers.AsNoTracking();
        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(customer => customer.FirstName.ToLower().Contains(normalizedSearch)
                || customer.LastName.ToLower().Contains(normalizedSearch)
                || customer.Email.ToLower().Contains(normalizedSearch));
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<Customer> ordered = sortBy switch
        {
            "LastName" => descending ? query.OrderByDescending(customer => customer.LastName) : query.OrderBy(customer => customer.LastName),
            "Email" => descending ? query.OrderByDescending(customer => customer.Email) : query.OrderBy(customer => customer.Email),
            _ => descending ? query.OrderByDescending(customer => customer.Id) : query.OrderBy(customer => customer.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<Customer> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Customer>(items, totalCount, page, pageSize);
    }

    public async Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Customers.AsNoTracking().FirstOrDefaultAsync(customer => customer.Id == id, ct);
    }

    public async Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        string normalizedEmail = customer.Email.Trim().ToLowerInvariant();
        bool emailExists = await _db.Customers.AnyAsync(
            existing => existing.Email.ToLower() == normalizedEmail,
            ct);
        if (emailExists)
        {
            throw new InvalidOperationException("Email is already used.");
        }

        if (string.IsNullOrWhiteSpace(customer.IdentityUserId))
        {
            customer.IdentityUserId = Guid.NewGuid().ToString("N");
        }

        if (customer.CreatedAt == default)
        {
            customer.CreatedAt = DateTime.UtcNow;
        }

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return customer;
    }

    public async Task<Customer> UpdateAsync(Customer customer, CancellationToken ct = default)
    {
        Customer existing = await _db.Customers.FirstOrDefaultAsync(item => item.Id == customer.Id, ct)
            ?? throw new KeyNotFoundException($"Customer {customer.Id} was not found.");

        string normalizedEmail = customer.Email.Trim().ToLowerInvariant();
        bool emailExists = await _db.Customers.AnyAsync(
            other => other.Id != customer.Id && other.Email.ToLower() == normalizedEmail,
            ct);
        if (emailExists)
        {
            throw new InvalidOperationException("Email is already used.");
        }

        existing.FirstName = customer.FirstName;
        existing.LastName = customer.LastName;
        existing.Email = customer.Email;
        existing.Phone = customer.Phone;
        existing.Address = customer.Address;

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        Customer customer = await _db.Customers.FirstOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new KeyNotFoundException($"Customer {id} was not found.");

        bool usedByReservation = await _db.Reservations.AnyAsync(reservation => reservation.CustomerId == id, ct);
        if (usedByReservation)
        {
            throw new EntityInUseException($"Customer {id} is used by at least one reservation.");
        }

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Customer>> SearchAsync(string text, int max, CancellationToken ct = default)
    {
        if (max <= 0)
        {
            return Array.Empty<Customer>();
        }

        IQueryable<Customer> query = _db.Customers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(text))
        {
            string normalizedText = text.Trim().ToLowerInvariant();
            query = query.Where(customer => customer.FirstName.ToLower().Contains(normalizedText)
                || customer.LastName.ToLower().Contains(normalizedText)
                || customer.Email.ToLower().Contains(normalizedText));
        }

        return await query.OrderBy(customer => customer.Id).Take(max).ToListAsync(ct);
    }
}
