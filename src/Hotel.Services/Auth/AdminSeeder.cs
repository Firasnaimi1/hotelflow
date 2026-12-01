using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Auth;

public class AdminSeeder : IAdminSeeder
{
    private readonly AppDbContext _db;
    private readonly IPasswordService _passwordService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(AppDbContext db, IPasswordService passwordService, IConfiguration configuration, ILogger<AdminSeeder> logger)
    {
        _db = db;
        _passwordService = passwordService;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await _db.AppUsers.AnyAsync(user => user.Role == UserRole.Admin, ct))
        {
            return;
        }

        string email = _configuration["Seed:AdminEmail"] ?? string.Empty;
        string password = _configuration["Seed:AdminPassword"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var admin = new AppUser
        {
            FullName = email,
            Email = email,
            PasswordHash = _passwordService.Hash(password),
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _db.AppUsers.Add(admin);
        await _db.SaveChangesAsync(ct);
    }
}
