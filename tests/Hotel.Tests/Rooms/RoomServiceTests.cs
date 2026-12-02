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

public sealed class RoomServiceTests
{
    [Fact]
    public async Task GetPagedAsync_SortByNumber_ReturnsOrderedRooms()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Rooms.AddRange(
            NewRoom("103", 1, RoomStatus.Available),
            NewRoom("101", 1, RoomStatus.Available),
            NewRoom("102", 2, RoomStatus.Available));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new RoomListOptions { SortBy = "Number", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { "101", "102", "103" },
            result.Items.Select(room => room.Number).ToArray());
    }

    [Fact]
    public async Task GetPagedAsync_UnknownSortBy_SortsById()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Rooms.AddRange(
            NewRoom("103", 1, RoomStatus.Available),
            NewRoom("101", 1, RoomStatus.Available),
            NewRoom("102", 2, RoomStatus.Available));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var options = new RoomListOptions { SortBy = "Inconnu", Page = 1, PageSize = 20 };

        var result = await service.GetPagedAsync(options);

        Assert.Equal(new[] { 1, 2, 3 }, result.Items.Select(room => room.Id).ToArray());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyActiveRooms()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Rooms.AddRange(
            NewRoom("101", 1, RoomStatus.Available),
            NewRoom("102", 1, RoomStatus.OutOfService),
            NewRoom("103", 2, RoomStatus.Available));
        await db.SaveChangesAsync();

        var service = CreateService(db);

        IReadOnlyList<Room> result = await service.GetAllAsync();

        Assert.Equal(new[] { "101", "103" }, result.Select(room => room.Number).ToArray());
    }

    [Fact]
    public async Task CreateAsync_DuplicateNumber_ThrowsInvalidOperationException()
    {
        using AppDbContext db = TestDbFactory.Create();
        db.Rooms.Add(NewRoom("101", 1, RoomStatus.Available));
        await db.SaveChangesAsync();

        var service = CreateService(db);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CreateAsync(NewRoom("101", 2, RoomStatus.Available)));
    }

    [Fact]
    public async Task DeleteAsync_RoomWithReservations_ThrowsEntityInUseException()
    {
        using AppDbContext db = TestDbFactory.Create();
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
        var room = NewRoom("101", 1, RoomStatus.Available);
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

        await Assert.ThrowsAsync<EntityInUseException>(() => service.DeleteAsync(room.Id));
    }

    [Fact]
    public async Task UpdateAsync_NotFound_ThrowsKeyNotFoundException()
    {
        using AppDbContext db = TestDbFactory.Create();
        var service = CreateService(db);
        var missing = NewRoom("999", 1, RoomStatus.Available);
        missing.Id = 999;

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(missing));
    }

    private static RoomService CreateService(AppDbContext db)
    {
        return new RoomService(db, NullLogger<RoomService>.Instance);
    }

    private static Room NewRoom(string number, int floor, RoomStatus status)
    {
        return new Room
        {
            Number = number,
            Floor = floor,
            RoomTypeId = 1,
            Status = status
        };
    }
}
