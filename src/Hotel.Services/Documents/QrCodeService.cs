using Hotel.Core.Abstractions;

namespace Hotel.Services.Documents;

public class QrCodeService : IQrCodeService
{
    public QrCodeService()
    {
    }

    public byte[] Generate(string reference, int pixelsPerModule = 10) => throw new NotImplementedException();
}
