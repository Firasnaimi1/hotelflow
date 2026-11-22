using Hotel.Core.Abstractions;

namespace Hotel.Services.Documents;

public class PdfService : IPdfService
{
    public PdfService()
    {
    }

    public Task<byte[]> GenerateReservationVoucherAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();
}
