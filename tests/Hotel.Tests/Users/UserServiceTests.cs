using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Users;
using Hotel.Data;
using Hotel.Services.Users;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Users;

public sealed class UserServiceTests
{
    [Fact]
    public async Task GetPagedAsync_SortByEmail_ReturnsOrderedUsers()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.AppUsers.AddRange(
            new AppUser { FullName = "Zoe", Email = "zoe@example.com", PasswordHash = "hash", Role = UserRole.Employee, IsActive = true },
            new AppUser { FullName = "Ana", Email = "ana@example.com", PasswordHash = "hash", Role = UserRole.Admin, IsActive = true },
            new AppUser { FullName = "Mia", Email = "mia@example.com", PasswordHash = "hash", Role = UserRole.Employee, IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new UserListOptions { SortBy = "Email", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { "ana@example.com", "mia@example.com", "zoe@example.com" },
            result.Items.Select(user => user.Email).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_UnknownSortBy_SortsById()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.AppUsers.AddRange(
            new AppUser { FullName = "Zoe", Email = "zoe@example.com", PasswordHash = "hash", Role = UserRole.Employee, IsActive = true },
            new AppUser { FullName = "Ana", Email = "ana@example.com", PasswordHash = "hash", Role = UserRole.Admin, IsActive = true },
            new AppUser { FullName = "Mia", Email = "mia@example.com", PasswordHash = "hash", Role = UserRole.Employee, IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new UserListOptions { SortBy = "Inconnu", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { 1, 2, 3 }, result.Items.Select(user => user.Id).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_PageBeyondLast_ReturnsEmptyItems()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.AppUsers.AddRange(
            new AppUser { FullName = "Ana", Email = "ana@example.com", PasswordHash = "hash", Role = UserRole.Admin, IsActive = true },
            new AppUser { FullName = "Mia", Email = "mia@example.com", PasswordHash = "hash", Role = UserRole.Employee, IsActive = true });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new UserListOptions { SortBy = "Id", Page = 999, PageSize = 10 };

        var result = await service.GetPagedAsync(options);

        Assert.Empty(result.Items);
        Assert.Equal(2, result.TotalCount);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ThrowsEmailAlreadyUsedException()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.AppUsers.Add(new AppUser
        {
            FullName = "Existing",
            Email = "User@Example.com",
            PasswordHash = "hash",
            Role = UserRole.Employee,
            IsActive = true
        });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var duplicate = new AppUser
        {
            FullName = "Duplicate",
            Email = "user@example.com",
            Role = UserRole.Employee,
            IsActive = true
        };

        await Assert.ThrowsAsync<EmailAlreadyUsedException>(() => service.CreateAsync(duplicate, "secret"));
    }

    [Fact]
    public async Task UpdateAsync_NullPassword_KeepsExistingHash()
    {
        using AppDbContext db = TestDbFactory.Create();
        var existing = new AppUser
        {
            FullName = "Ana",
            Email = "ana@example.com",
            PasswordHash = "stored-hash",
            Role = UserRole.Employee,
            IsActive = true
        };
        db.AppUsers.Add(existing);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var update = new AppUser
        {
            Id = existing.Id,
            FullName = "Ana",
            Email = "ana@example.com",
            Role = UserRole.Admin,
            IsActive = false
        };

        await service.UpdateAsync(update, null);

        AppUser stored = await db.AppUsers.AsNoTracking().SingleAsync(user => user.Id == existing.Id);
        Assert.Equal("stored-hash", stored.PasswordHash);
        Assert.Equal(UserRole.Admin, stored.Role);
        Assert.False(stored.IsActive);
    }

    [Fact]
    public async Task DeleteAsync_ExistingUser_RemovesUser()
    {
        using AppDbContext db = TestDbFactory.Create();
        var existing = new AppUser
        {
            FullName = "Ana",
            Email = "ana@example.com",
            PasswordHash = "hash",
            Role = UserRole.Employee,
            IsActive = true
        };
        db.AppUsers.Add(existing);
        await db.SaveChangesAsync();

        var service = CreateService(db);

        await service.DeleteAsync(existing.Id);

        Assert.False(await db.AppUsers.AnyAsync(user => user.Id == existing.Id));
    }

    [Fact]
    public async Task EmailExistsAsync_ExcludedId_ReturnsFalse()
    {
        using AppDbContext db = TestDbFactory.Create();
        var first = new AppUser
        {
            FullName = "Ana",
            Email = "ana@example.com",
            PasswordHash = "hash",
            Role = UserRole.Admin,
            IsActive = true
        };
        var second = new AppUser
        {
            FullName = "Mia",
            Email = "mia@example.com",
            PasswordHash = "hash",
            Role = UserRole.Employee,
            IsActive = true
        };
        db.AppUsers.AddRange(first, second);
        await db.SaveChangesAsync();

        var service = CreateService(db);

        Assert.False(await service.EmailExistsAsync(first.Email, first.Id));
        Assert.True(await service.EmailExistsAsync(second.Email, first.Id));
    }

    private static UserService CreateService(AppDbContext db)
    {
        return new UserService(db, new StubPasswordService(), NullLogger<UserService>.Instance);
    }

    private sealed class StubPasswordService : IPasswordService
    {
        public string Hash(string plain)
        {
            return "hash:" + plain;
        }

        public bool Verify(string plain, string hash)
        {
            return hash == Hash(plain);
        }
    }
}
