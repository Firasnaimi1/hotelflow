using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Auth;
using Hotel.Data;
using Hotel.Services.Auth;
using Hotel.Services.Users;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;

namespace Hotel.Tests.Auth;

public sealed class AuthServiceTests
{
    private const string PlainPassword = "Secret123!";

    [Fact]
    public async Task LoginAsync_ValidAdmin_ReturnsSuccess()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("admin@example.com", UserRole.Admin, true, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        AuthResult result = await CreateAuthService(db, passwordService).LoginAsync("admin@example.com", PlainPassword);

        Assert.True(result.Success);
        Assert.NotNull(result.User);
        Assert.Equal("admin@example.com", result.User.Email);
        Assert.Null(result.Error);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsFailure()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("admin@example.com", UserRole.Admin, true, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        AuthResult result = await CreateAuthService(db, passwordService).LoginAsync("missing@example.com", PlainPassword);

        AssertFailure(result);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsFailure()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("admin@example.com", UserRole.Admin, true, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        AuthResult result = await CreateAuthService(db, passwordService).LoginAsync("admin@example.com", "Wrong123!");

        AssertFailure(result);
    }

    [Fact]
    public async Task LoginAsync_InactiveAccount_ReturnsFailure()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("admin@example.com", UserRole.Admin, false, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        AuthResult result = await CreateAuthService(db, passwordService).LoginAsync("admin@example.com", PlainPassword);

        AssertFailure(result);
    }

    [Fact]
    public async Task LoginAsync_NonAdminRole_ReturnsFailure()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("employee@example.com", UserRole.Employee, true, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        AuthResult result = await CreateAuthService(db, passwordService).LoginAsync("employee@example.com", PlainPassword);

        AssertFailure(result);
    }

    [Fact]
    public async Task SeedAsync_ExistingAdmin_DoesNothing()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();
        db.AppUsers.Add(CreateUser("existing@example.com", UserRole.Admin, true, passwordService.Hash(PlainPassword)));
        await db.SaveChangesAsync();

        await CreateSeeder(db, passwordService, CreateConfiguration("new@example.com")).SeedAsync();

        Assert.Equal(1, await db.AppUsers.CountAsync());
        Assert.False(await db.AppUsers.AnyAsync(user => user.Email == "new@example.com"));
    }

    [Fact]
    public async Task SeedAsync_NoAdmin_CreatesAdmin()
    {
        using AppDbContext db = TestDbFactory.Create();
        IPasswordService passwordService = CreatePasswordService();

        await CreateSeeder(db, passwordService, CreateConfiguration("admin@example.com")).SeedAsync();

        AppUser admin = await db.AppUsers.SingleAsync();
        Assert.Equal("admin@example.com", admin.Email);
        Assert.Equal(UserRole.Admin, admin.Role);
        Assert.True(admin.IsActive);
        Assert.NotEqual(PlainPassword, admin.PasswordHash);
        Assert.True(passwordService.Verify(PlainPassword, admin.PasswordHash));
    }

    [Fact]
    public void Hash_And_Verify_RoundTrip()
    {
        IPasswordService service = CreatePasswordService();

        string hash = service.Hash(string.Empty);

        Assert.True(service.Verify(string.Empty, hash));
        Assert.False(service.Verify(PlainPassword, hash));
    }

    private static void AssertFailure(AuthResult result)
    {
        Assert.False(result.Success);
        Assert.Null(result.User);
        Assert.Equal("Identifiants invalides.", result.Error);
    }

    private static AppUser CreateUser(string email, UserRole role, bool isActive, string passwordHash)
    {
        return new AppUser
        {
            FullName = email,
            Email = email,
            PasswordHash = passwordHash,
            Role = role,
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static IPasswordService CreatePasswordService()
    {
        return new BcryptPasswordService(NullLogger<BcryptPasswordService>.Instance);
    }

    private static AuthService CreateAuthService(AppDbContext db, IPasswordService passwordService)
    {
        return new AuthService(db, new UserService(db, passwordService, NullLogger<UserService>.Instance),
            passwordService, NullLogger<AuthService>.Instance);
    }

    private static AdminSeeder CreateSeeder(AppDbContext db, IPasswordService passwordService, IConfiguration configuration)
    {
        return new AdminSeeder(db, passwordService, configuration, NullLogger<AdminSeeder>.Instance);
    }

    private static IConfiguration CreateConfiguration(string adminEmail)
    {
        return new StubConfiguration(new Dictionary<string, string?>
        {
            ["Seed:AdminEmail"] = adminEmail,
            ["Seed:AdminPassword"] = PlainPassword
        });
    }

    private sealed class StubConfiguration : IConfiguration
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public StubConfiguration(IReadOnlyDictionary<string, string?> values)
        {
            _values = values;
        }

        public string? this[string key]
        {
            get => _values.TryGetValue(key, out string? value) ? value : null;
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren() => Array.Empty<IConfigurationSection>();

        public IChangeToken GetReloadToken() => throw new NotSupportedException();

        public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
    }
}
