using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Accounts;
using Hotel.Data;
using Hotel.Services.Accounts;
using Hotel.Tests.Support;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Hotel.Tests.Accounts;

public sealed class CustomerAccountServiceTests
{
    [Fact]
    public async Task RegisterAsync_NewEmail_CreatesUserAndCustomer()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        RegisterRequest request = new()
        {
            Email = "client@example.com",
            Password = "Secret123!",
            FirstName = "Jean",
            LastName = "Dupont",
            Phone = "0600000000"
        };

        RegisterResult result = await service.RegisterAsync(request);

        Assert.True(result.Succeeded);
        IdentityUser? identityUser = await userManager.FindByEmailAsync(request.Email);
        Assert.NotNull(identityUser);
        Customer? customer = await db.Customers.FirstOrDefaultAsync(c => c.IdentityUserId == identityUser.Id);
        Assert.NotNull(customer);
        Assert.Equal(request.Email, customer.Email);
        Assert.Equal(request.FirstName, customer.FirstName);
        Assert.Equal(request.LastName, customer.LastName);
    }

    [Fact]
    public async Task RegisterAsync_ExistingEmail_ThrowsEmailAlreadyUsedException()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        IdentityUser existing = new() { UserName = "client@example.com", Email = "client@example.com" };
        IdentityResult createResult = await userManager.CreateAsync(existing, "Secret123!");
        Assert.True(createResult.Succeeded);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        RegisterRequest request = new()
        {
            Email = "client@example.com",
            Password = "Secret123!",
            FirstName = "Jean",
            LastName = "Dupont",
            Phone = "0600000000"
        };

        await Assert.ThrowsAsync<EmailAlreadyUsedException>(() => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_IdentityFailure_ThrowsEmailAlreadyUsedException()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        RegisterRequest request = new()
        {
            Email = "client@example.com",
            Password = "weak",
            FirstName = "Jean",
            LastName = "Dupont",
            Phone = "0600000000"
        };

        await Assert.ThrowsAsync<EmailAlreadyUsedException>(() => service.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_EmptyPhone_PersistsNullPhone()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        RegisterRequest request = new()
        {
            Email = "client@example.com",
            Password = "Secret123!",
            FirstName = "Jean",
            LastName = "Dupont",
            Phone = string.Empty
        };

        await service.RegisterAsync(request);

        Customer customer = await db.Customers.SingleAsync(c => c.Email == request.Email);
        Assert.True(string.IsNullOrWhiteSpace(customer.Phone));
    }

    [Fact]
    public async Task GetProfileAsync_ExistingEmail_ReturnsProfile()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        IdentityUser identityUser = await CreateIdentityUserAsync(userManager, "client@example.com");
        db.Customers.Add(new Customer
        {
            FirstName = "Jean",
            LastName = "Dupont",
            Email = "client@example.com",
            Phone = "0600000000",
            IdentityUserId = identityUser.Id,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        CustomerProfile? profile = await service.GetProfileAsync(identityUser.Id);

        Assert.NotNull(profile);
        Assert.Equal("client@example.com", profile.Email);
        Assert.Equal("Jean", profile.FirstName);
        Assert.Equal("Dupont", profile.LastName);
        Assert.Equal("0600000000", profile.Phone);
    }

    [Fact]
    public async Task GetProfileAsync_UnknownEmail_ThrowsInvalidOperationException()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetProfileAsync("unknown-id"));
    }

    [Fact]
    public async Task UpdateProfileAsync_ValidRequest_UpdatesCustomer()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        IdentityUser identityUser = await CreateIdentityUserAsync(userManager, "client@example.com");
        db.Customers.Add(new Customer
        {
            FirstName = "Jean",
            LastName = "Dupont",
            Email = "client@example.com",
            Phone = "0600000000",
            IdentityUserId = identityUser.Id,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        UpdateProfileRequest request = new()
        {
            FirstName = "Marie",
            LastName = "Martin",
            Phone = "0700000000",
            Address = "1 rue Test"
        };

        await service.UpdateProfileAsync(identityUser.Id, request);

        Customer updated = await db.Customers.SingleAsync(c => c.IdentityUserId == identityUser.Id);
        Assert.Equal("Marie", updated.FirstName);
        Assert.Equal("Martin", updated.LastName);
        Assert.Equal("0700000000", updated.Phone);
    }

    [Fact]
    public async Task GetCustomerIdAsync_ExistingEmail_ReturnsId()
    {
        using AppDbContext db = TestDbFactory.Create();
        UserManager<IdentityUser> userManager = CreateUserManager(db);
        CustomerAccountService service = new(userManager, db, NullLogger<CustomerAccountService>.Instance);
        IdentityUser identityUser = await CreateIdentityUserAsync(userManager, "client@example.com");
        Customer customer = new()
        {
            FirstName = "Jean",
            LastName = "Dupont",
            Email = "client@example.com",
            Phone = "0600000000",
            IdentityUserId = identityUser.Id,
            CreatedAt = DateTime.UtcNow
        };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        int? customerId = await service.GetCustomerIdAsync(identityUser.Id);

        Assert.Equal(customer.Id, customerId);
    }

    private static async Task<IdentityUser> CreateIdentityUserAsync(UserManager<IdentityUser> userManager, string email)
    {
        IdentityUser identityUser = new() { UserName = email, Email = email };
        IdentityResult result = await userManager.CreateAsync(identityUser, "Secret123!");
        Assert.True(result.Succeeded);
        return identityUser;
    }

    private static UserManager<IdentityUser> CreateUserManager(AppDbContext db)
    {
        UserStore<IdentityUser> store = new(db);
        IOptions<IdentityOptions> options = Options.Create(new IdentityOptions
        {
            Password =
            {
                RequireDigit = true,
                RequiredLength = 6,
                RequireLowercase = false,
                RequireUppercase = false,
                RequireNonAlphanumeric = false
            },
            User =
            {
                RequireUniqueEmail = true
            }
        });

        UserManager<IdentityUser> userManager = new(
            store,
            options,
            new PasswordHasher<IdentityUser>(),
            Array.Empty<IUserValidator<IdentityUser>>(),
            [new PasswordValidator<IdentityUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<IdentityUser>>.Instance);

        userManager.UserValidators.Add(new UserValidator<IdentityUser>());
        return userManager;
    }
}
