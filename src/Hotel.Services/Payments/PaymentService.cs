using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Payments;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Payments;

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _db;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(AppDbContext db, ILogger<PaymentService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<Payment>> GetPagedAsync(PaymentListOptions options, CancellationToken ct = default)
    {
        IQueryable<Payment> query = _db.Payments.AsNoTracking();

        if (options?.ReservationId is int reservationId)
        {
            query = query.Where(payment => payment.ReservationId == reservationId);
        }

        if (options?.Method is PaymentMethod method)
        {
            query = query.Where(payment => payment.Method == method);
        }

        if (options?.From is DateTime from)
        {
            query = query.Where(payment => payment.PaidAt >= from);
        }

        if (options?.To is DateTime to)
        {
            query = query.Where(payment => payment.PaidAt <= to);
        }

        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLower();
            query = query.Where(payment => payment.Note != null && payment.Note.ToLower().Contains(normalizedSearch));
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<Payment> ordered = sortBy switch
        {
            "PaidAtUtc" => descending ? query.OrderByDescending(payment => payment.PaidAt) : query.OrderBy(payment => payment.PaidAt),
            "PaidAt" => descending ? query.OrderByDescending(payment => payment.PaidAt) : query.OrderBy(payment => payment.PaidAt),
            "Amount" => descending ? query.OrderByDescending(payment => payment.Amount) : query.OrderBy(payment => payment.Amount),
            _ => descending ? query.OrderByDescending(payment => payment.Id) : query.OrderBy(payment => payment.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<Payment> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Payment>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<Payment>> GetByReservationAsync(int reservationId, CancellationToken ct = default)
    {
        return await _db.Payments.AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .OrderBy(payment => payment.Id)
            .ToListAsync(ct);
    }

    public async Task<Payment> AddAsync(int reservationId, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default)
    {
        Reservation reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.Status == ReservationStatus.Cancelled)
        {
            throw new ReservationStateException("Cannot record a payment for a cancelled reservation.");
        }

        if (amount <= 0)
        {
            throw new ArgumentException("Amount must be greater than zero.", nameof(amount));
        }

        List<decimal> amounts = await _db.Payments.AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .Select(payment => payment.Amount)
            .ToListAsync(ct);
        decimal totalPaid = amounts.Sum();
        decimal remaining = reservation.TotalAmount - totalPaid;
        if (amount > remaining)
        {
            throw new InvalidOperationException("Amount exceeds the remaining balance.");
        }

        Payment payment = new Payment
        {
            ReservationId = reservationId,
            Amount = amount,
            Method = method,
            PaidAt = DateTime.UtcNow,
            Note = note
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Payment of {Amount} recorded for reservation {Reference}", payment.Amount, reservation.Reference);
        return payment;
    }

    public async Task<decimal> GetTotalPaidAsync(int reservationId, CancellationToken ct = default)
    {
        List<decimal> amounts = await _db.Payments.AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .Select(payment => payment.Amount)
            .ToListAsync(ct);
        return amounts.Sum();
    }

    public async Task<decimal> GetRemainingAsync(int reservationId, CancellationToken ct = default)
    {
        Reservation reservation = await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(item => item.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} was not found.");

        List<decimal> amounts = await _db.Payments.AsNoTracking()
            .Where(payment => payment.ReservationId == reservationId)
            .Select(payment => payment.Amount)
            .ToListAsync(ct);
        decimal totalPaid = amounts.Sum();

        decimal remaining = reservation.TotalAmount - totalPaid;
        return remaining < 0 ? 0m : remaining;
    }
}
