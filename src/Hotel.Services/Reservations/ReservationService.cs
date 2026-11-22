using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Accounts;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Auth;
using Hotel.Core.Models.Customers;
using Hotel.Core.Models.Dashboard;
using Hotel.Core.Models.Email;
using Hotel.Core.Models.ImportExport;
using Hotel.Core.Models.Payments;
using Hotel.Core.Models.Reservations;
using Hotel.Core.Models.Rooms;
using Hotel.Core.Models.Settings;
using Hotel.Core.Models.Users;

namespace Hotel.Services.Reservations;

public class ReservationService : IReservationService
{
    public ReservationService()
    {
    }

    public Task<PagedResult<Reservation>> GetPagedAsync(ReservationListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation?> GetByReferenceAsync(string reference, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation> CreateAsync(int customerId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation> UpdateAsync(int reservationId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation> ConfirmAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Reservation> CancelAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();
}
