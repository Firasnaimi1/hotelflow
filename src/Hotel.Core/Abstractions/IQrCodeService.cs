#nullable enable

namespace Hotel.Core.Abstractions;

public interface IQrCodeService
{
    byte[] Generate(string reference, int pixelsPerModule = 10);
}
