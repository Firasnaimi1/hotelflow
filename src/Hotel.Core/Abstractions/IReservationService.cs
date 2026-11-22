#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Reservations;

namespace Hotel.Core.Abstractions;

public interface IReservationService
{
    Task<PagedResult<Reservation>> GetPagedAsync(ReservationListOptions options, CancellationToken ct = default);
    Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<Reservation?> GetByReferenceAsync(string reference, CancellationToken ct = default);
    Task<Reservation> CreateAsync(int customerId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default);
    Task<Reservation> UpdateAsync(int reservationId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default);
    Task<Reservation> ConfirmAsync(int reservationId, CancellationToken ct = default);
    Task<Reservation> CancelAsync(int reservationId, CancellationToken ct = default);
}
