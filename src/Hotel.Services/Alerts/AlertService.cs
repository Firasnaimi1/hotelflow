using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.Alerts;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Alerts;

public class AlertService : IAlertService
{
    private readonly AppDbContext _db;
    private readonly ILogger<AlertService> _logger;

    public AlertService(AppDbContext db, ILogger<AlertService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<AlertItem>> GetAlertsAsync(DateOnly today, CancellationToken ct = default)
    {
        var reservations = await _db.Reservations.AsNoTracking()
            .Where(reservation => reservation.Status != ReservationStatus.Cancelled && reservation.Status != ReservationStatus.Completed)
            .Select(reservation => new
            {
                reservation.Id,
                reservation.Reference,
                reservation.CheckIn,
                reservation.CheckOut,
                reservation.Status,
                reservation.TotalAmount
            })
            .ToListAsync(ct);

        List<int> reservationIds = reservations.Select(reservation => reservation.Id).ToList();
        var payments = await _db.Payments.AsNoTracking()
            .Where(payment => reservationIds.Contains(payment.ReservationId))
            .Select(payment => new { payment.ReservationId, payment.Amount })
            .ToListAsync(ct);

        Dictionary<int, decimal> paidByReservation = payments
            .GroupBy(payment => payment.ReservationId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        List<AlertItem> alerts = new List<AlertItem>();
        foreach (var reservation in reservations)
        {
            if (reservation.Status == ReservationStatus.Confirmed && reservation.CheckIn == today)
            {
                alerts.Add(new AlertItem(AlertType.ArrivalToday, $"Arrival expected today for reservation {reservation.Reference}", reservation.Id, today));
            }

            if (reservation.Status == ReservationStatus.Confirmed && reservation.CheckOut == today)
            {
                alerts.Add(new AlertItem(AlertType.DepartureToday, $"Departure expected today for reservation {reservation.Reference}", reservation.Id, today));
            }

            if (reservation.Status == ReservationStatus.Confirmed)
            {
                decimal totalPaid = paidByReservation.TryGetValue(reservation.Id, out decimal paid) ? paid : 0m;
                decimal remaining = reservation.TotalAmount - totalPaid;
                if (remaining > 0m)
                {
                    alerts.Add(new AlertItem(AlertType.PendingPayment, $"Pending payment for reservation {reservation.Reference}", reservation.Id, today));
                }
            }

            if (reservation.Status == ReservationStatus.Pending)
            {
                alerts.Add(new AlertItem(AlertType.UnconfirmedReservation, $"Reservation {reservation.Reference} is waiting for confirmation", reservation.Id, today));
            }
        }

        return alerts.OrderBy(alert => alert.ReservationId).ThenBy(alert => alert.Type).ToList();
    }
}
