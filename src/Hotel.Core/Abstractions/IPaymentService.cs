#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Payments;

namespace Hotel.Core.Abstractions;

public interface IPaymentService
{
    Task<PagedResult<Payment>> GetPagedAsync(PaymentListOptions options, CancellationToken ct = default);
    Task<IReadOnlyList<Payment>> GetByReservationAsync(int reservationId, CancellationToken ct = default);
    Task<Payment> AddAsync(int reservationId, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default);
    Task<decimal> GetTotalPaidAsync(int reservationId, CancellationToken ct = default);
    Task<decimal> GetRemainingAsync(int reservationId, CancellationToken ct = default);
}
