using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.Dashboard;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _db;
    private readonly IAlertService _alertService;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(AppDbContext db, IAlertService alertService, ILogger<DashboardService> logger)
    {
        _db = db;
        _alertService = alertService;
        _logger = logger;
    }

    public async Task<DashboardStats> GetStatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        DateOnly start = from <= to ? from : to;
        DateOnly end = from <= to ? to : from;

        IQueryable<Hotel.Core.Entities.Reservation> reservationsInRange = _db.Reservations.AsNoTracking()
            .Where(reservation => reservation.CheckIn >= start && reservation.CheckIn <= end);

        int totalReservations = await reservationsInRange.CountAsync(ct);
        int confirmedReservations = await reservationsInRange.CountAsync(reservation => reservation.Status == ReservationStatus.Confirmed, ct);
        int cancelledReservations = await reservationsInRange.CountAsync(reservation => reservation.Status == ReservationStatus.Cancelled, ct);
        int pendingReservations = await reservationsInRange.CountAsync(reservation => reservation.Status == ReservationStatus.Pending, ct);

        decimal totalRevenue = (decimal)(await _db.Payments.AsNoTracking()
            .Where(payment => _db.Reservations.Any(reservation =>
                reservation.Id == payment.ReservationId
                && reservation.Status != ReservationStatus.Cancelled
                && reservation.CheckIn >= start
                && reservation.CheckIn <= end))
            .Select(payment => (double?)payment.Amount)
            .SumAsync(ct) ?? 0d);

        int totalRooms = await _db.Rooms.AsNoTracking().CountAsync(ct);
        int periodDays = end.DayNumber - start.DayNumber + 1;
        int availableNights = totalRooms * periodDays;

        int occupiedNights = 0;
        if (availableNights > 0)
        {
            var occupiedReservations = await _db.Reservations.AsNoTracking()
                .Where(reservation => reservation.Status == ReservationStatus.Confirmed)
                .Where(reservation => reservation.CheckIn < end.AddDays(1) && reservation.CheckOut > start)
                .Select(reservation => new { reservation.CheckIn, reservation.CheckOut })
                .ToListAsync(ct);

            foreach (var reservation in occupiedReservations)
            {
                DateOnly overlapStart = reservation.CheckIn > start ? reservation.CheckIn : start;
                DateOnly overlapEndExclusive = reservation.CheckOut < end.AddDays(1) ? reservation.CheckOut : end.AddDays(1);
                int nights = overlapEndExclusive.DayNumber - overlapStart.DayNumber;
                if (nights > 0)
                {
                    occupiedNights += nights;
                }
            }
        }

        double occupancyRate = availableNights <= 0 ? 0d : (double)occupiedNights / availableNights;
        if (occupancyRate < 0d)
        {
            occupancyRate = 0d;
        }

        if (occupancyRate > 1d)
        {
            occupancyRate = 1d;
        }

        await _alertService.GetAlertsAsync(end, ct);

        DashboardStats stats = new DashboardStats
        {
            TotalReservations = totalReservations,
            ConfirmedReservations = confirmedReservations,
            CancelledReservations = cancelledReservations,
            PendingReservations = pendingReservations,
            TotalRevenue = totalRevenue,
            OccupiedRoomsToday = 0,
            TotalRooms = totalRooms,
            OccupancyRate = occupancyRate,
            ReservationsPerDay = new List<DailyCountPoint>(),
            RevenuePerDay = new List<DailyRevenuePoint>(),
            ReservationsByStatus = new Dictionary<ReservationStatus, int>()
        };

        _logger.LogDebug("Dashboard stats computed from {From} to {To}", start, end);
        return stats;
    }
}
