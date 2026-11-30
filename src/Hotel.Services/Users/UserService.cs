using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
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
using Hotel.Core.Exceptions;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Users;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IPasswordService _passwordService;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext db, IPasswordService passwordService, ILogger<UserService> logger)
    {
        _db = db;
        _passwordService = passwordService;
        _logger = logger;
    }

    public async Task<PagedResult<AppUser>> GetPagedAsync(UserListOptions options, CancellationToken ct = default)
    {
        IQueryable<AppUser> query = _db.AppUsers.AsNoTracking();
        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(user => user.Email.ToLower().Contains(normalizedSearch)
                || user.FullName.ToLower().Contains(normalizedSearch));
        }

        UserRole? role = options?.Role;
        if (role.HasValue)
        {
            query = query.Where(user => user.Role == role.Value);
        }

        bool? isActive = options?.IsActive;
        if (isActive.HasValue)
        {
            query = query.Where(user => user.IsActive == isActive.Value);
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<AppUser> ordered = sortBy switch
        {
            "Email" => descending ? query.OrderByDescending(user => user.Email) : query.OrderBy(user => user.Email),
            "Role" => descending ? query.OrderByDescending(user => user.Role) : query.OrderBy(user => user.Role),
            _ => descending ? query.OrderByDescending(user => user.Id) : query.OrderBy(user => user.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<AppUser> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<AppUser>(items, totalCount, page, pageSize);
    }

    public async Task<AppUser?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.AppUsers.AsNoTracking().FirstOrDefaultAsync(user => user.Id == id, ct);
    }

    public async Task<AppUser> CreateAsync(AppUser user, string plainPassword, CancellationToken ct = default)
    {
        if (await EmailExistsAsync(user.Email, null, ct))
        {
            throw new EmailAlreadyUsedException("Email is already used.");
        }

        user.PasswordHash = _passwordService.Hash(plainPassword);
        if (string.IsNullOrWhiteSpace(user.FullName))
        {
            user.FullName = user.Email;
        }

        if (user.CreatedAt == default)
        {
            user.CreatedAt = DateTime.UtcNow;
        }

        _db.AppUsers.Add(user);
        await _db.SaveChangesAsync(ct);
        return user;
    }

    public async Task<AppUser> UpdateAsync(AppUser user, string? newPlainPassword, CancellationToken ct = default)
    {
        AppUser existing = await _db.AppUsers.FirstOrDefaultAsync(item => item.Id == user.Id, ct)
            ?? throw new EntityNotFoundException($"User {user.Id} was not found.");

        if (!string.Equals(existing.Email, user.Email, StringComparison.OrdinalIgnoreCase)
            && await EmailExistsAsync(user.Email, user.Id, ct))
        {
            throw new EmailAlreadyUsedException("Email is already used.");
        }

        existing.Email = user.Email;
        existing.Role = user.Role;
        existing.IsActive = user.IsActive;
        if (!string.IsNullOrWhiteSpace(user.FullName))
        {
            existing.FullName = user.FullName;
        }
        else if (string.IsNullOrWhiteSpace(existing.FullName))
        {
            existing.FullName = existing.Email;
        }

        if (newPlainPassword != null)
        {
            existing.PasswordHash = _passwordService.Hash(newPlainPassword);
        }

        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        AppUser user = await _db.AppUsers.FirstOrDefaultAsync(item => item.Id == id, ct)
            ?? throw new EntityNotFoundException($"User {id} was not found.");

        _db.AppUsers.Remove(user);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken ct = default)
    {
        string normalizedEmail = email.Trim().ToLowerInvariant();
        return await _db.AppUsers.AnyAsync(
            user => user.Email.ToLower() == normalizedEmail && (!excludeId.HasValue || user.Id != excludeId.Value),
            ct);
    }
}
