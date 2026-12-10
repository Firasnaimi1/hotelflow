using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Dashboard;
using Hotel.Data;
using Hotel.Services.Dashboard;
using Hotel.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Dashboard;

public sealed class DashboardServiceTests
{
    [Fact]
    public async Task GetStatsAsync_DateRange_CountsReservations()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly from = new DateOnly(2026, 12, 1);
        DateOnly to = new DateOnly(2026, 12, 31);
        await SeedReservationAsync(db, "HF-D-001", ReservationStatus.Pending, new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 6), 100m);
        await SeedReservationAsync(db, "HF-D-002", ReservationStatus.Confirmed, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), 200m);
        await SeedReservationAsync(db, "HF-D-003", ReservationStatus.Confirmed, new DateOnly(2026, 11, 20), new DateOnly(2026, 11, 21), 150m);
        FakeAlertService alertService = new FakeAlertService();
        DashboardService service = CreateService(db, alertService);

        DashboardStats stats = await service.GetStatsAsync(from, to);

        Assert.Equal(2, stats.TotalReservations);
    }

    [Fact]
    public async Task GetStatsAsync_ConfirmedOnly_CountsConfirmed()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly from = new DateOnly(2026, 12, 1);
        DateOnly to = new DateOnly(2026, 12, 31);
        await SeedReservationAsync(db, "HF-C-001", ReservationStatus.Pending, new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 6), 100m);
        await SeedReservationAsync(db, "HF-C-002", ReservationStatus.Confirmed, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), 200m);
        await SeedReservationAsync(db, "HF-C-003", ReservationStatus.Cancelled, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 16), 120m);
        DashboardService service = CreateService(db, new FakeAlertService());

        DashboardStats stats = await service.GetStatsAsync(from, to);

        Assert.Equal(1, stats.ConfirmedReservations);
    }

    [Fact]
    public async Task GetStatsAsync_Payments_SumsRevenue()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly from = new DateOnly(2026, 12, 1);
        DateOnly to = new DateOnly(2026, 12, 31);
        Reservation confirmed = await SeedReservationAsync(db, "HF-R-001", ReservationStatus.Confirmed, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12), 200m);
        Reservation cancelled = await SeedReservationAsync(db, "HF-R-002", ReservationStatus.Cancelled, new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 13), 300m);
        db.Payments.Add(new Payment { ReservationId = confirmed.Id, Amount = 120m, Method = PaymentMethod.Cash, PaidAt = DateTime.UtcNow });
        db.Payments.Add(new Payment { ReservationId = confirmed.Id, Amount = 30m, Method = PaymentMethod.Card, PaidAt = DateTime.UtcNow });
        db.Payments.Add(new Payment { ReservationId = cancelled.Id, Amount = 999m, Method = PaymentMethod.Card, PaidAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        DashboardService service = CreateService(db, new FakeAlertService());

        DashboardStats stats = await service.GetStatsAsync(from, to);

        Assert.Equal(150m, stats.TotalRevenue);
    }

    [Fact]
    public async Task GetStatsAsync_EmptyRange_ReturnsZeroes()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly from = new DateOnly(2026, 12, 1);
        DateOnly to = new DateOnly(2026, 12, 31);
        DashboardService service = CreateService(db, new FakeAlertService());

        DashboardStats stats = await service.GetStatsAsync(from, to);

        Assert.Equal(0, stats.TotalReservations);
        Assert.Equal(0, stats.ConfirmedReservations);
        Assert.Equal(0m, stats.TotalRevenue);
        Assert.Equal(0d, stats.OccupancyRate);
    }

    [Fact]
    public async Task GetStatsAsync_Alerts_UsesAlertService()
    {
        using AppDbContext db = TestDbFactory.Create();
        DateOnly from = new DateOnly(2026, 12, 1);
        DateOnly to = new DateOnly(2026, 12, 31);
        FakeAlertService alertService = new FakeAlertService
        {
            Alerts = new List<AlertItem>
            {
                new AlertItem(AlertType.ArrivalToday, "Arrival", 1, to),
                new AlertItem(AlertType.PendingPayment, "Payment", 2, to)
            }
        };
        DashboardService service = CreateService(db, alertService);

        await service.GetStatsAsync(from, to);

        Assert.Equal(to, alertService.LastRequestedDate);
        Assert.Equal(1, alertService.CallCount);
    }

    private static DashboardService CreateService(AppDbContext db, IAlertService alertService)
    {
        return new DashboardService(db, alertService, NullLogger<DashboardService>.Instance);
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

    private sealed class FakeAlertService : IAlertService
    {
        public IReadOnlyList<AlertItem> Alerts { get; set; } = Array.Empty<AlertItem>();
        public DateOnly LastRequestedDate { get; private set; }
        public int CallCount { get; private set; }

        public Task<IReadOnlyList<AlertItem>> GetAlertsAsync(DateOnly today, CancellationToken ct = default)
        {
            LastRequestedDate = today;
            CallCount++;
            return Task.FromResult(Alerts);
        }
    }
}
