using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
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

namespace Hotel.Services.Payments;

public class PaymentService : IPaymentService
{
    public PaymentService()
    {
    }

    public Task<PagedResult<Payment>> GetPagedAsync(PaymentListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<IReadOnlyList<Payment>> GetByReservationAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<Payment> AddAsync(int reservationId, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<decimal> GetTotalPaidAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<decimal> GetRemainingAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();
}
