using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Reservations;
using Hotel.Data;
using Hotel.Services.Availability;
using Hotel.Services.Reservations;
using Hotel.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Reservations;

public sealed class ReservationServiceTests
{
    [Fact]
    public async Task CreateAsync_ValidData_CreatesPendingReservation()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 120m);
        ReservationService service = CreateService(db);

        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(240m, reservation.TotalAmount);
        Assert.Equal(customerId, reservation.CustomerId);
        Assert.Equal(roomId, reservation.RoomId);
    }

    [Fact]
    public async Task CreateAsync_OverlappingReservation_ThrowsReservationConflictException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        await Assert.ThrowsAsync<ReservationConflictException>(() =>
            service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 13)));
    }

    [Fact]
    public async Task CreateAsync_CheckOutBeforeCheckIn_ThrowsArgumentException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 10)));
    }

    [Fact]
    public async Task CreateAsync_UnknownRoom_ThrowsKeyNotFoundException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, _) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CreateAsync(customerId, 999, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12)));
    }

    [Fact]
    public async Task CreateAsync_UnknownCustomer_ThrowsKeyNotFoundException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (_, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CreateAsync(999, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12)));
    }

    [Fact]
    public async Task CreateAsync_ReferenceFormat_MatchesPattern()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);

        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Assert.Matches("^HF-[0-9]{8}-[A-Z0-9]{6}$", reservation.Reference);
    }

    [Fact]
    public async Task UpdateAsync_ExcludesSelf_AllowsSameDates()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Reservation updated = await service.UpdateAsync(reservation.Id, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Assert.Equal(reservation.Id, updated.Id);
        Assert.Equal(new DateOnly(2026, 12, 10), updated.CheckIn);
        Assert.Equal(new DateOnly(2026, 12, 12), updated.CheckOut);
    }

    [Fact]
    public async Task UpdateAsync_RecalculatesTotalAmount()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        RoomType roomType = new RoomType { Label = "Suite", Description = "Suite", Capacity = 2, PricePerNight = 150m };
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();
        Room otherRoom = new Room { Number = "102", Floor = 1, RoomTypeId = roomType.Id, Status = RoomStatus.Available };
        db.Rooms.Add(otherRoom);
        await db.SaveChangesAsync();
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Reservation updated = await service.UpdateAsync(reservation.Id, otherRoom.Id, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 13));

        Assert.Equal(450m, updated.TotalAmount);
        Assert.Equal(otherRoom.Id, updated.RoomId);
    }

    [Fact]
    public async Task ConfirmAsync_Pending_SetsConfirmed()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));

        Reservation confirmed = await service.ConfirmAsync(reservation.Id);

        Assert.Equal(ReservationStatus.Confirmed, confirmed.Status);
    }

    [Fact]
    public async Task ConfirmAsync_AlreadyConfirmed_ThrowsReservationStateException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));
        await service.ConfirmAsync(reservation.Id);

        await Assert.ThrowsAsync<ReservationStateException>(() => service.ConfirmAsync(reservation.Id));
    }

    [Fact]
    public async Task CancelAsync_Completed_ThrowsReservationStateException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));
        reservation.Status = ReservationStatus.Completed;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ReservationStateException>(() => service.CancelAsync(reservation.Id));
    }

    [Fact]
    public async Task CancelAsync_AlreadyCancelled_ThrowsReservationStateException()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));
        await service.CancelAsync(reservation.Id);

        await Assert.ThrowsAsync<ReservationStateException>(() => service.CancelAsync(reservation.Id));
    }

    [Fact]
    public async Task CancelAsync_Confirmed_SetsCancelled()
    {
        using AppDbContext db = TestDbFactory.Create();
        (int customerId, int roomId) = await SeedCustomerAndRoomAsync(db, 100m);
        ReservationService service = CreateService(db);
        Reservation reservation = await service.CreateAsync(customerId, roomId, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12));
        await service.ConfirmAsync(reservation.Id);

        Reservation cancelled = await service.CancelAsync(reservation.Id);

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
    }

    private static ReservationService CreateService(AppDbContext db)
    {
        AvailabilityService availabilityService = new AvailabilityService(db, NullLogger<AvailabilityService>.Instance);
        return new ReservationService(db, availabilityService, new ReferenceGenerator(), NullLogger<ReservationService>.Instance);
    }

    private static async Task<(int CustomerId, int RoomId)> SeedCustomerAndRoomAsync(AppDbContext db, decimal pricePerNight)
    {
        Customer customer = new Customer
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@example.com",
            Phone = "0600000000",
            Address = "Address",
            IdentityUserId = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTime.UtcNow
        };
        db.Customers.Add(customer);

        RoomType roomType = new RoomType
        {
            Label = "Standard",
            Description = "Standard room",
            Capacity = 2,
            PricePerNight = pricePerNight
        };
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();

        Room room = new Room
        {
            Number = "101",
            Floor = 1,
            RoomTypeId = roomType.Id,
            Status = RoomStatus.Available
        };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        return (customer.Id, room.Id);
    }
}
