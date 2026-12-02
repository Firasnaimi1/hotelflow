using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Rooms;
using Hotel.Data;
using Hotel.Services.Rooms;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Rooms;

public sealed class RoomTypeServiceTests
{
    [Fact]
    public async Task GetPagedAsync_SortByPricePerNight_ReturnsOrderedTypes()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.RoomTypes.AddRange(
            NewRoomType("Suite", 250m, 4),
            NewRoomType("Simple", 80m, 1),
            NewRoomType("Double", 120m, 2));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new RoomTypeListOptions { SortBy = "PricePerNight", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { "Simple", "Double", "Suite" },
            result.Items.Select(roomType => roomType.Label).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_UnknownSortBy_SortsById()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.RoomTypes.AddRange(
            NewRoomType("Suite", 250m, 4),
            NewRoomType("Simple", 80m, 1),
            NewRoomType("Double", 120m, 2));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new RoomTypeListOptions { SortBy = "Inconnu", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { 1, 2, 3 }, result.Items.Select(roomType => roomType.Id).ToArray());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsAllTypes()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.RoomTypes.AddRange(
            NewRoomType("Simple", 80m, 1),
            NewRoomType("Double", 120m, 2));
        await db.SaveChangesAsync();

        var service = CreateService(db);

        IReadOnlyList<RoomType> result = await service.GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Equal(new[] { "Simple", "Double" }, result.Select(roomType => roomType.Label).ToArray());
    }

    [Fact]
    public async Task CreateAsync_NegativePrice_ThrowsArgumentException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(NewRoomType("Simple", -10m, 1)));
    }

    [Fact]
    public async Task DeleteAsync_TypeWithReservations_ThrowsEntityInUseException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var roomType = NewRoomType("Simple", 80m, 1);
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();

        var customer = new Customer
        {
            FirstName = "Ana",
            LastName = "Alpha",
            Email = "ana@example.com",
            Phone = "0600000000",
            Address = "Adresse",
            IdentityUserId = "id-ana",
            CreatedAt = DateTime.UtcNow
        };
        db.Customers.Add(customer);
        var room = new Room { Number = "101", Floor = 1, RoomTypeId = roomType.Id, Status = RoomStatus.Available };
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

        await Assert.ThrowsAsync<EntityInUseException>(() => service.DeleteAsync(roomType.Id));
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ThrowsKeyNotFoundException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var service = CreateService(db);
        var missing = NewRoomType("Ghost", 100m, 2);
        missing.Id = 999;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(missing));
    }

    private static RoomTypeService CreateService(AppDbContext db)
    {
        return new RoomTypeService(db, NullLogger<RoomTypeService>.Instance);
    }

    private static RoomType NewRoomType(string label, decimal pricePerNight, int capacity)
    {
        return new RoomType
        {
            Label = label,
            Description = $"Type {label}",
            PricePerNight = pricePerNight,
            Capacity = capacity
        };
    }
}
