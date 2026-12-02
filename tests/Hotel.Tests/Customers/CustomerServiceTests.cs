using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Customers;
using Hotel.Data;
using Hotel.Services.Customers;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Customers;

public sealed class CustomerServiceTests
{
    [Fact]
    public async Task GetPagedAsync_SortByLastName_ReturnsOrderedCustomers()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Customers.AddRange(
            NewCustomer("Zoe", "Zulu", "zoe@example.com", "id-zoe"),
            NewCustomer("Ana", "Alpha", "ana@example.com", "id-ana"),
            NewCustomer("Mia", "Mike", "mia@example.com", "id-mia"));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new CustomerListOptions { SortBy = "LastName", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { "Alpha", "Mike", "Zulu" },
            result.Items.Select(customer => customer.LastName).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_UnknownSortBy_SortsById()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Customers.AddRange(
            NewCustomer("Zoe", "Zulu", "zoe@example.com", "id-zoe"),
            NewCustomer("Ana", "Alpha", "ana@example.com", "id-ana"),
            NewCustomer("Mia", "Mike", "mia@example.com", "id-mia"));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new CustomerListOptions { SortBy = "Inconnu", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { 1, 2, 3 }, result.Items.Select(customer => customer.Id).ToArray());
    }

    [Fact]
    public async Task SearchAsync_MaxResults_LimitsRows()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Customers.AddRange(
            NewCustomer("Zoe", "Zulu", "zoe@example.com", "id-zoe"),
            NewCustomer("Ana", "Alpha", "ana@example.com", "id-ana"),
            NewCustomer("Mia", "Mike", "mia@example.com", "id-mia"));
        await db.SaveChangesAsync();

        var service = CreateService(db);

        IReadOnlyList<Customer> result = await service.SearchAsync("example", 2);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ThrowsInvalidOperationException()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Customers.Add(NewCustomer("Ana", "Alpha", "User@Example.com", "id-ana"));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var duplicate = NewCustomer("Duplicate", "Person", "user@example.com", "id-duplicate");

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(duplicate));
    }

    [Fact]
    public async Task DeleteAsync_CustomerWithReservations_ThrowsEntityInUseException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var customer = NewCustomer("Ana", "Alpha", "ana@example.com", "id-ana");
        db.Customers.Add(customer);
        var room = new Room { Number = "101", Floor = 1, RoomTypeId = 1, Status = RoomStatus.Available };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        db.Reservations.Add(new Reservation
        {
            Reference = "REF-0001",
            CustomerId = customer.Id,
            Customer = customer,
            RoomId = room.Id,
            Room = room,
            CheckIn = new DateOnly(2026, 1, 1),
            CheckOut = new DateOnly(2026, 1, 3),
            TotalAmount = 200m,
            Status = ReservationStatus.Confirmed,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = CreateService(db);

        await Assert.ThrowsAsync<EntityInUseException>(() => service.DeleteAsync(customer.Id));
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ThrowsKeyNotFoundException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var service = CreateService(db);
        var missing = NewCustomer("Ghost", "Client", "ghost@example.com", "id-ghost");
        missing.Id = 999;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(missing));
    }

    private static CustomerService CreateService(AppDbContext db)
    {
        return new CustomerService(db, NullLogger<CustomerService>.Instance);
    }

    private static Customer NewCustomer(string firstName, string lastName, string email, string identityUserId)
    {
        return new Customer
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            Phone = "0600000000",
            Address = "Adresse",
            IdentityUserId = identityUserId,
            CreatedAt = DateTime.UtcNow
        };
    }
}
