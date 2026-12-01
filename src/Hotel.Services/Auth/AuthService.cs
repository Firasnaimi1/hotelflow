using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Auth;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Auth;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IUserService _userService;
    private readonly IPasswordService _passwordService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext db, IUserService userService, IPasswordService passwordService, ILogger<AuthService> logger)
    {
        _db = db;
        _userService = userService;
        _passwordService = passwordService;
        _logger = logger;
    }

    public async Task<AuthResult> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogWarning("Login failed for {Email}", email);
            return Failure();
        }

        string normalizedEmail = email.Trim();
        AppUser? user = await _db.AppUsers.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Email.ToLower() == normalizedEmail.ToLowerInvariant(), ct);
        if (user == null
            || !_passwordService.Verify(password, user.PasswordHash)
            || !user.IsActive
            || user.Role != UserRole.Admin)
        {
            _logger.LogWarning("Login failed for {Email}", email);
            return Failure();
        }

        _logger.LogInformation("User {Email} logged in", user.Email);
        return new AuthResult { Success = true, User = user };
    }

    private static AuthResult Failure()
    {
        return new AuthResult { Success = false, Error = "Identifiants invalides." };
    }
}
