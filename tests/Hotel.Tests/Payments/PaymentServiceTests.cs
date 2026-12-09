using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Payments;
using Hotel.Data;
using Hotel.Services.Payments;
using Hotel.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Payments;

public sealed class PaymentServiceTests
{
    [Fact]
    public async Task AddAsync_ValidAmount_CreatesPayment()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 300m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);

        Payment payment = await service.AddAsync(reservation.Id, 100m, PaymentMethod.Card, "note");

        Assert.Equal(reservation.Id, payment.ReservationId);
        Assert.Equal(100m, payment.Amount);
        Assert.Equal(PaymentMethod.Card, payment.Method);
        Assert.Equal("note", payment.Note);
        Assert.Single(db.Payments);
    }

    [Fact]
    public async Task AddAsync_ZeroAmount_ThrowsArgumentException()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 300m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddAsync(reservation.Id, 0m, PaymentMethod.Cash, null));
    }

    [Fact]
    public async Task AddAsync_NegativeAmount_ThrowsArgumentException()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 300m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.AddAsync(reservation.Id, -10m, PaymentMethod.Cash, null));
    }

    [Fact]
    public async Task AddAsync_AmountAboveRemaining_ThrowsInvalidOperationException()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 100m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);
        await service.AddAsync(reservation.Id, 80m, PaymentMethod.Cash, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddAsync(reservation.Id, 20.01m, PaymentMethod.Cash, null));
    }

    [Fact]
    public async Task AddAsync_CancelledReservation_ThrowsReservationStateException()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 100m, ReservationStatus.Cancelled);
        PaymentService service = CreateService(db);

        await Assert.ThrowsAsync<ReservationStateException>(() =>
            service.AddAsync(reservation.Id, 50m, PaymentMethod.Cash, null));
    }

    [Fact]
    public async Task GetTotalPaidAsync_SumsPayments()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 300m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);
        await service.AddAsync(reservation.Id, 100m, PaymentMethod.Cash, null);
        await service.AddAsync(reservation.Id, 50m, PaymentMethod.Card, null);

        decimal totalPaid = await service.GetTotalPaidAsync(reservation.Id);

        Assert.Equal(150m, totalPaid);
    }

    [Fact]
    public async Task GetRemainingAsync_AfterFullPayment_ReturnsZero()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 200m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);
        await service.AddAsync(reservation.Id, 120m, PaymentMethod.Cash, null);
        await service.AddAsync(reservation.Id, 80m, PaymentMethod.Transfer, null);

        decimal remaining = await service.GetRemainingAsync(reservation.Id);

        Assert.Equal(0m, remaining);
    }

    [Fact]
    public async Task GetPagedAsync_UnknownSortBy_SortsById()
    {
        using AppDbContext db = TestDbFactory.Create();
        Reservation reservation = await SeedReservationAsync(db, 500m, ReservationStatus.Confirmed);
        PaymentService service = CreateService(db);
        await service.AddAsync(reservation.Id, 50m, PaymentMethod.Cash, null);
        await service.AddAsync(reservation.Id, 75m, PaymentMethod.Card, null);

        PagedResult<Payment> result = await service.GetPagedAsync(new PaymentListOptions
        {
            SortBy = "Unknown",
            Page = 1,
            PageSize = 10
        });

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.True(result.Items[0].Id < result.Items[1].Id);
    }

    private static PaymentService CreateService(AppDbContext db)
    {
        return new PaymentService(db, NullLogger<PaymentService>.Instance);
    }

    private static async Task<Reservation> SeedReservationAsync(AppDbContext db, decimal totalAmount, ReservationStatus status)
    {
        string suffix = Guid.NewGuid().ToString("N");
        Customer customer = new Customer
        {
            FirstName = "John",
            LastName = "Doe",
            Email = $"john.{suffix}@example.com",
            Phone = "0600000000",
            Address = "Address",
            IdentityUserId = $"identity-{suffix}",
            CreatedAt = DateTime.UtcNow
        };

        RoomType roomType = new RoomType
        {
            Label = $"Standard-{suffix}",
            Description = "Standard room",
            Capacity = 2,
            PricePerNight = totalAmount
        };
        db.RoomTypes.Add(roomType);
        await db.SaveChangesAsync();

        Room room = new Room
        {
            Number = $"R{suffix.Substring(0, 3)}",
            Floor = 1,
            RoomTypeId = roomType.Id,
            Status = RoomStatus.Available
        };
        db.Rooms.Add(room);
        await db.SaveChangesAsync();

        Reservation reservation = new Reservation
        {
            Reference = $"HF-{suffix.Substring(0, 12).ToUpperInvariant()}",
            Customer = customer,
            Room = room,
            CheckIn = new DateOnly(2026, 12, 10),
            CheckOut = new DateOnly(2026, 12, 11),
            TotalAmount = totalAmount,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }
}
