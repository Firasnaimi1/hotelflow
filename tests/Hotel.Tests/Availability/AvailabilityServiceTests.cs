using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Rooms;
using Hotel.Data;
using Hotel.Services.Availability;
using Hotel.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Availability;

public sealed class AvailabilityServiceTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly End = new(2026, 1, 3);

    [Fact]
    public async Task IsRoomAvailableAsync_NoOverlap_ReturnsTrue()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        Customer customer = await AddCustomerAsync(db);
        await AddReservationAsync(db, customer, room, new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 7), ReservationStatus.Confirmed);

        var service = CreateService(db);

        bool available = await service.IsRoomAvailableAsync(room.Id, Start, End);

        Assert.True(available);
    }

    [Fact]
    public async Task IsRoomAvailableAsync_Overlap_ReturnsFalse()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        Customer customer = await AddCustomerAsync(db);
        await AddReservationAsync(db, customer, room, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3), ReservationStatus.Confirmed);

        var service = CreateService(db);

        bool available = await service.IsRoomAvailableAsync(room.Id, Start, End);

        Assert.False(available);
    }

    [Fact]
    public async Task IsRoomAvailableAsync_CancelledReservation_IgnoresIt()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        Customer customer = await AddCustomerAsync(db);
        await AddReservationAsync(db, customer, room, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3), ReservationStatus.Cancelled);

        var service = CreateService(db);

        bool available = await service.IsRoomAvailableAsync(room.Id, Start, End);

        Assert.True(available);
    }

    [Fact]
    public async Task IsRoomAvailableAsync_InactiveRoom_ReturnsFalse()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.OutOfService);

        var service = CreateService(db);

        bool available = await service.IsRoomAvailableAsync(room.Id, Start, End);

        Assert.False(available);
    }

    [Fact]
    public async Task IsRoomAvailableAsync_CheckOutBeforeCheckIn_ThrowsArgumentException()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.Available);

        var service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.IsRoomAvailableAsync(room.Id, new DateOnly(2026, 1, 5), new DateOnly(2026, 1, 3)));
    }

    [Fact]
    public async Task IsRoomAvailableAsync_ExcludedReservation_IgnoresIt()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room room = await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        Customer customer = await AddCustomerAsync(db);
        Reservation reservation = await AddReservationAsync(db, customer, room, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3), ReservationStatus.Confirmed);

        var service = CreateService(db);

        bool available = await service.IsRoomAvailableAsync(room.Id, Start, End, reservation.Id);

        Assert.True(available);
    }

    [Fact]
    public async Task GetAvailableRoomsAsync_RoomTypeFilter_ReturnsMatchingRooms()
    {
        using AppDbContext db = TestDbFactory.Create();
        await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        await AddRoomAsync(db, "201", 2, RoomStatus.Available);

        var service = CreateService(db);

        IReadOnlyList<Room> rooms = await service.GetAvailableRoomsAsync(Start, End, 1);

        Assert.Single(rooms);
        Assert.Equal("101", rooms[0].Number);
    }

    [Fact]
    public async Task GetAvailabilityAsync_AllRooms_ReturnsSlots()
    {
        using AppDbContext db = TestDbFactory.Create();
        Room freeRoom = await AddRoomAsync(db, "101", 1, RoomStatus.Available);
        Room busyRoom = await AddRoomAsync(db, "102", 1, RoomStatus.Available);
        Customer customer = await AddCustomerAsync(db);
        Reservation reservation = await AddReservationAsync(db, customer, busyRoom, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 3), ReservationStatus.Confirmed);

        var service = CreateService(db);

        IReadOnlyList<RoomAvailabilityItem> slots = await service.GetAvailabilityAsync(Start, End);

        Assert.Equal(2, slots.Count);
        RoomAvailabilityItem freeSlot = slots.Single(slot => slot.Room.Id == freeRoom.Id);
        RoomAvailabilityItem busySlot = slots.Single(slot => slot.Room.Id == busyRoom.Id);
        Assert.True(freeSlot.IsAvailable);
        Assert.Null(freeSlot.ConflictingReservationId);
        Assert.False(busySlot.IsAvailable);
        Assert.Equal(reservation.Id, busySlot.ConflictingReservationId);
    }

    private static AvailabilityService CreateService(AppDbContext db)
    {
        return new AvailabilityService(db, NullLogger<AvailabilityService>.Instance);
    }

    private static async Task<Room> AddRoomAsync(AppDbContext db, string number, int roomTypeId, RoomStatus status)
    {
        var room = new Room
        {
            Number = number,
            Floor = 1,
            RoomTypeId = roomTypeId,
            Status = status
        };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();
        return room;
    }

    private static async Task<Customer> AddCustomerAsync(AppDbContext db)
    {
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
        await db.SaveChangesAsync();
        return customer;
    }

    private static async Task<Reservation> AddReservationAsync(AppDbContext db, Customer customer, Room room, DateOnly checkIn, DateOnly checkOut, ReservationStatus status)
    {
        var reservation = new Reservation
        {
            Reference = $"REF-{Guid.NewGuid():N}",
            CustomerId = customer.Id,
            Customer = customer,
            RoomId = room.Id,
            Room = room,
            CheckIn = checkIn,
            CheckOut = checkOut,
            TotalAmount = 200m,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }
}
