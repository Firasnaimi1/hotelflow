using System.Data;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Reservations;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.Reservations;

public class ReservationService : IReservationService
{
    private readonly AppDbContext _db;
    private readonly IAvailabilityService _availabilityService;
    private readonly ReferenceGenerator _referenceGenerator;
    private readonly ILogger<ReservationService> _logger;

    public ReservationService(AppDbContext db, IAvailabilityService availabilityService, ReferenceGenerator referenceGenerator, ILogger<ReservationService> logger)
    {
        _db = db;
        _availabilityService = availabilityService;
        _referenceGenerator = referenceGenerator;
        _logger = logger;
    }

    public async Task<PagedResult<Reservation>> GetPagedAsync(ReservationListOptions options, CancellationToken ct = default)
    {
        IQueryable<Reservation> query = _db.Reservations.AsNoTracking();

        string? search = options?.Search;
        if (!string.IsNullOrWhiteSpace(search))
        {
            string normalizedSearch = search.Trim().ToLowerInvariant();
            query = query.Where(reservation => reservation.Reference.ToLower().Contains(normalizedSearch));
        }

        if (options?.Status is ReservationStatus status)
        {
            query = query.Where(reservation => reservation.Status == status);
        }

        if (options?.CustomerId is int customerId)
        {
            query = query.Where(reservation => reservation.CustomerId == customerId);
        }

        if (options?.From is DateOnly from)
        {
            query = query.Where(reservation => reservation.CheckIn >= from);
        }

        if (options?.To is DateOnly to)
        {
            query = query.Where(reservation => reservation.CheckOut <= to);
        }

        int totalCount = await query.CountAsync(ct);
        string sortBy = options?.SortBy ?? string.Empty;
        bool descending = options?.SortDescending ?? false;
        IOrderedQueryable<Reservation> ordered = sortBy switch
        {
            "Reference" => descending ? query.OrderByDescending(reservation => reservation.Reference) : query.OrderBy(reservation => reservation.Reference),
            "CheckIn" => descending ? query.OrderByDescending(reservation => reservation.CheckIn) : query.OrderBy(reservation => reservation.CheckIn),
            "TotalAmount" => descending ? query.OrderByDescending(reservation => reservation.TotalAmount) : query.OrderBy(reservation => reservation.TotalAmount),
            _ => descending ? query.OrderByDescending(reservation => reservation.Id) : query.OrderBy(reservation => reservation.Id)
        };

        int page = options?.Page > 0 ? options.Page : 1;
        int pageSize = options?.PageSize > 0 ? options.PageSize : 20;
        List<Reservation> items = await ordered.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<Reservation>(items, totalCount, page, pageSize);
    }

    public async Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(reservation => reservation.Id == id, ct);
    }

    public async Task<Reservation?> GetByReferenceAsync(string reference, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        string normalizedReference = reference.Trim();
        return await _db.Reservations.AsNoTracking().FirstOrDefaultAsync(reservation => reservation.Reference == normalizedReference, ct);
    }

    public async Task<Reservation> CreateAsync(int customerId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default)
    {
        EnsureValidDates(checkIn, checkOut);

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

        Room room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(item => item.Id == roomId, ct)
            ?? throw new KeyNotFoundException($"Room {roomId} was not found.");

        bool customerExists = await _db.Customers.AsNoTracking().AnyAsync(item => item.Id == customerId, ct);
        if (!customerExists)
        {
            throw new KeyNotFoundException($"Customer {customerId} was not found.");
        }

        bool isAvailable = await _availabilityService.IsRoomAvailableAsync(roomId, checkIn, checkOut, null, ct);
        if (!isAvailable)
        {
            throw new ReservationConflictException("Room is not available for the selected period.");
        }

        RoomType roomType = await _db.RoomTypes.AsNoTracking().FirstOrDefaultAsync(item => item.Id == room.RoomTypeId, ct)
            ?? throw new KeyNotFoundException($"Room type {room.RoomTypeId} was not found.");

        int nights = checkOut.DayNumber - checkIn.DayNumber;
        decimal totalAmount = nights * roomType.PricePerNight;
        string reference = _referenceGenerator.Generate(checkIn);

        Reservation reservation = new Reservation
        {
            Reference = reference,
            CustomerId = customerId,
            RoomId = roomId,
            CheckIn = checkIn,
            CheckOut = checkOut,
            TotalAmount = totalAmount,
            Status = ReservationStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        reservation.Customer = null!;
        reservation.Room = null!;

        _db.Reservations.Add(reservation);
        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        _logger.LogInformation("Reservation {Reference} created for customer {CustomerId}", reservation.Reference, reservation.CustomerId);
        return reservation;
    }

    public async Task<Reservation> UpdateAsync(int reservationId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default)
    {
        EnsureValidDates(checkIn, checkOut);

        Reservation reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} was not found.");

        Room room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(item => item.Id == roomId, ct)
            ?? throw new KeyNotFoundException($"Room {roomId} was not found.");

        bool isAvailable = await _availabilityService.IsRoomAvailableAsync(roomId, checkIn, checkOut, reservationId, ct);
        if (!isAvailable)
        {
            throw new ReservationConflictException("Room is not available for the selected period.");
        }

        RoomType roomType = await _db.RoomTypes.AsNoTracking().FirstOrDefaultAsync(item => item.Id == room.RoomTypeId, ct)
            ?? throw new KeyNotFoundException($"Room type {room.RoomTypeId} was not found.");

        int nights = checkOut.DayNumber - checkIn.DayNumber;
        reservation.RoomId = roomId;
        reservation.CheckIn = checkIn;
        reservation.CheckOut = checkOut;
        reservation.TotalAmount = nights * roomType.PricePerNight;

        await _db.SaveChangesAsync(ct);
        return reservation;
    }

    public async Task<Reservation> ConfirmAsync(int reservationId, CancellationToken ct = default)
    {
        Reservation reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.Status != ReservationStatus.Pending)
        {
            throw new ReservationStateException("Only pending reservations can be confirmed.");
        }

        reservation.Status = ReservationStatus.Confirmed;
        reservation.ConfirmedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return reservation;
    }

    public async Task<Reservation> CancelAsync(int reservationId, CancellationToken ct = default)
    {
        Reservation reservation = await _db.Reservations.FirstOrDefaultAsync(item => item.Id == reservationId, ct)
            ?? throw new KeyNotFoundException($"Reservation {reservationId} was not found.");

        if (reservation.Status == ReservationStatus.Completed || reservation.Status == ReservationStatus.Cancelled)
        {
            throw new ReservationStateException("Completed or cancelled reservations cannot be cancelled.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Reservation {Reference} cancelled", reservation.Reference);
        return reservation;
    }

    private static void EnsureValidDates(DateOnly checkIn, DateOnly checkOut)
    {
        if (checkOut <= checkIn)
        {
            throw new ArgumentException("Check-out must be after check-in.");
        }
    }
}
