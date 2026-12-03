using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Accounts;
using Hotel.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Accounts;

public class CustomerAccountService : ICustomerAccountService
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ILogger<CustomerAccountService> _logger;

    public CustomerAccountService(UserManager<IdentityUser> userManager, AppDbContext db, ILogger<CustomerAccountService> logger)
    {
        _userManager = userManager;
        _db = db;
        _logger = logger;
    }

    public async Task<RegisterResult> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        string email = request.Email?.Trim() ?? string.Empty;
        IdentityUser? existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            throw new EmailAlreadyUsedException();
        }

        IdentityUser identityUser = new()
        {
            UserName = email,
            Email = email
        };

        IdentityResult identityResult = await _userManager.CreateAsync(identityUser, request.Password);
        if (!identityResult.Succeeded)
        {
            throw new EmailAlreadyUsedException();
        }

        Customer customer = new()
        {
            FirstName = request.FirstName?.Trim() ?? string.Empty,
            LastName = request.LastName?.Trim() ?? string.Empty,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? string.Empty : request.Phone.Trim(),
            IdentityUserId = identityUser.Id,
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch
        {
            await _userManager.DeleteAsync(identityUser);
            throw;
        }

        return new RegisterResult
        {
            Succeeded = true,
            CustomerId = customer.Id
        };
    }

    public async Task<CustomerProfile?> GetProfileAsync(string identityUserId, CancellationToken ct = default)
    {
        Customer? customer = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdentityUserId == identityUserId, ct);
        if (customer is null)
        {
            throw new InvalidOperationException("Customer not found.");
        }

        return new CustomerProfile
        {
            CustomerId = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address
        };
    }

    public async Task UpdateProfileAsync(string identityUserId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        Customer? customer = await _db.Customers.FirstOrDefaultAsync(c => c.IdentityUserId == identityUserId, ct);
        if (customer is null)
        {
            throw new InvalidOperationException("Customer not found.");
        }

        customer.FirstName = request.FirstName?.Trim() ?? string.Empty;
        customer.LastName = request.LastName?.Trim() ?? string.Empty;
        customer.Phone = request.Phone?.Trim() ?? string.Empty;
        customer.Address = request.Address?.Trim() ?? string.Empty;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<int?> GetCustomerIdAsync(string identityUserId, CancellationToken ct = default)
    {
        int? customerId = await _db.Customers
            .AsNoTracking()
            .Where(c => c.IdentityUserId == identityUserId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync(ct);
        if (customerId is null)
        {
            throw new InvalidOperationException("Customer not found.");
        }

        return customerId;
    }
}
