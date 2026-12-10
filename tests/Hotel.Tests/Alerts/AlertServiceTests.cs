using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Alerts;
using Hotel.Data;
using Hotel.Services.Alerts;
using Hotel.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Alerts;

public sealed class AlertServiceTests
{
    [Fact]
    public async Task GetAlertsAsync_ConfirmedArrivalToday_ReturnsArrivalToday()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        await SeedReservationAsync(db, "HF-ARR-001", ReservationStatus.Confirmed, today, today.AddDays(2), 200m);
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Contains(alerts, alert => alert.Type == AlertType.ArrivalToday);
    }

    [Fact]
    public async Task GetAlertsAsync_ConfirmedDepartureToday_ReturnsDepartureToday()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        await SeedReservationAsync(db, "HF-DEP-001", ReservationStatus.Confirmed, today.AddDays(-2), today, 200m);
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Contains(alerts, alert => alert.Type == AlertType.DepartureToday);
    }

    [Fact]
    public async Task GetAlertsAsync_ConfirmedWithRemaining_ReturnsPendingPayment()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        Reservation reservation = await SeedReservationAsync(db, "HF-PAY-001", ReservationStatus.Confirmed, today.AddDays(1), today.AddDays(3), 200m);
        db.Payments.Add(new Payment { ReservationId = reservation.Id, Amount = 50m, Method = PaymentMethod.Cash, PaidAt = DateTime.UtcNow, Note = "part" });
        await db.SaveChangesAsync();
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Contains(alerts, alert => alert.Type == AlertType.PendingPayment && alert.ReservationId == reservation.Id);
    }

    [Fact]
    public async Task GetAlertsAsync_Pending_ReturnsUnconfirmedReservation()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        await SeedReservationAsync(db, "HF-PEND-001", ReservationStatus.Pending, today.AddDays(1), today.AddDays(2), 200m);
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Contains(alerts, alert => alert.Type == AlertType.UnconfirmedReservation);
    }

    [Fact]
    public async Task GetAlertsAsync_Cancelled_IgnoresReservation()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        await SeedReservationAsync(db, "HF-CAN-001", ReservationStatus.Cancelled, today, today.AddDays(1), 200m);
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Empty(alerts);
    }

    [Fact]
    public async Task GetAlertsAsync_FullyPaid_NoPendingPayment()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        Reservation reservation = await SeedReservationAsync(db, "HF-FULL-001", ReservationStatus.Confirmed, today.AddDays(2), today.AddDays(3), 200m);
        db.Payments.Add(new Payment { ReservationId = reservation.Id, Amount = 200m, Method = PaymentMethod.Card, PaidAt = DateTime.UtcNow, Note = "full" });
        await db.SaveChangesAsync();
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.DoesNotContain(alerts, alert => alert.Type == AlertType.PendingPayment && alert.ReservationId == reservation.Id);
    }

    [Fact]
    public async Task GetAlertsAsync_NoAlerts_ReturnsEmptyList()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly today = new DateOnly(2026, 12, 10);
        AlertService service = CreateService(db);

        IReadOnlyList<AlertItem> alerts = await service.GetAlertsAsync(today);

        Assert.Empty(alerts);
    }

    private static AlertService CreateService(AppDbContext db)
    {
        return new AlertService(db, NullLogger<AlertService>.Instance);
    }

    private static async Task<Reservation> SeedReservationAsync(AppDbContext db, string reference, ReservationStatus status, DateOnly checkIn, DateOnly checkOut, decimal totalAmount)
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
            Reference = reference,
            Customer = customer,
            Room = room,
            CheckIn = checkIn,
            CheckOut = checkOut,
            TotalAmount = totalAmount,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }
}
