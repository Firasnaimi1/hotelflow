using System.Buffers.Binary;
using Hotel.Services.Documents;
using Microsoft.Extensions.Logging.Abstractions;

namespace Hotel.Tests.Documents;

public sealed class QrCodeServiceTests
{
    [Fact]
    public void Generate_ValidReference_ReturnsPngBytes()
    {
        var service = CreateService();

        byte[] result = service.Generate("RES-2026-001");

        byte[] expectedHeader = [137, 80, 78, 71, 13, 10, 26, 10];
        Assert.Equal(expectedHeader, result[..8]);
    }

    [Fact]
    public void Generate_LargerPixels_ReturnsLargerImage()
    {
        var service = CreateService();

        byte[] small = service.Generate("RES-2026-001", 10);
        byte[] large = service.Generate("RES-2026-001", 20);

        int smallWidth = ReadPngWidth(small);
        int largeWidth = ReadPngWidth(large);

        Assert.True(largeWidth > smallWidth);
    }

    [Fact]
    public void Generate_EmptyReference_ThrowsArgumentException()
    {
        var service = CreateService();

        Assert.Throws<ArgumentException>(() => service.Generate(string.Empty));
    }

    [Fact]
    public void Generate_SameReference_ReturnsSameBytes()
    {
        var service = CreateService();

        byte[] first = service.Generate("RES-2026-001", 10);
        byte[] second = service.Generate("RES-2026-001", 10);

        Assert.Equal(first, second);
    }

    private static QrCodeService CreateService()
    {
        return new QrCodeService(NullLogger<QrCodeService>.Instance);
    }

    private static int ReadPngWidth(byte[] pngBytes)
    {
        return BinaryPrimitives.ReadInt32BigEndian(pngBytes.AsSpan(16, 4));
    }
}
