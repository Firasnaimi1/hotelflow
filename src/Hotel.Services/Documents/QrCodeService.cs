using Hotel.Core.Abstractions;
using Microsoft.Extensions.Logging;
using QRCoder;

namespace Hotel.Services.Documents;

public class QrCodeService : IQrCodeService
{
    private readonly ILogger<QrCodeService> _logger;

    public QrCodeService(ILogger<QrCodeService> logger)
    {
        _logger = logger;
    }

    public byte[] Generate(string reference, int pixelsPerModule = 10)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            throw new ArgumentException("Reference cannot be empty.", nameof(reference));
        }

        if (pixelsPerModule <= 0)
        {
            throw new ArgumentException("Pixels per module must be greater than zero.", nameof(pixelsPerModule));
        }

        return PngByteQRCodeHelper.GetQRCode(reference, QRCodeGenerator.ECCLevel.Q, pixelsPerModule);
    }
}
