#nullable enable

using System.Threading;
using System.Threading.Tasks;

namespace Hotel.Core.Abstractions;

public interface IPdfService
{
    Task<byte[]> GenerateReservationVoucherAsync(int reservationId, CancellationToken ct = default);
}
