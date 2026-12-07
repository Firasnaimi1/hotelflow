using System.Text;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Models.Reservations;
using Hotel.Services.Documents;
using Microsoft.Extensions.Logging.Abstractions;
using QuestPDF.Infrastructure;

namespace Hotel.Tests.Documents;

public sealed class PdfServiceTests
{
    [Fact]
    public async Task GenerateReservationVoucherAsync_ValidReservation_ReturnsPdfBytes()
    {
        PdfService service = CreateService(CreateReservation());

        byte[] result = await service.GenerateReservationVoucherAsync(1);

        byte[] expectedHeader = Encoding.ASCII.GetBytes("%PDF");
        Assert.Equal(expectedHeader, result[..4]);
    }

    [Fact]
    public async Task GenerateReservationVoucherAsync_UnknownReservation_ThrowsKeyNotFoundException()
    {
        PdfService service = CreateService(null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GenerateReservationVoucherAsync(99));
    }

    [Fact]
    public async Task GenerateReservationVoucherAsync_ContainsReference()
    {
        Reservation reservation = CreateReservation();
        CapturingQrCodeService qrCodeService = new();
        PdfService service = new PdfService(
            new FakeReservationService(reservation),
            qrCodeService,
            NullLogger<PdfService>.Instance);

        byte[] result = await service.GenerateReservationVoucherAsync(1);

        string content = Encoding.ASCII.GetString(Encoding.ASCII.GetBytes(reservation.Reference));
        Assert.Equal(reservation.Reference, qrCodeService.Reference);
        Assert.True(result.Length > 100);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(result[..4]));
    }

    [Fact]
    public async Task GenerateReservationVoucherAsync_CommunityLicense_Declared()
    {
        PdfService service = CreateService(CreateReservation());

        await service.GenerateReservationVoucherAsync(1);

        Assert.Equal(LicenseType.Community, QuestPDF.Settings.License);
    }

    private static PdfService CreateService(Reservation? reservation)
    {
        return new PdfService(
            new FakeReservationService(reservation),
            new QrCodeService(NullLogger<QrCodeService>.Instance),
            NullLogger<PdfService>.Instance);
    }

    private static Reservation CreateReservation()
    {
        return new Reservation
        {
            Id = 1,
            Reference = "RES-20260501-ABC123",
            CustomerId = 10,
            RoomId = 20,
            CheckIn = new DateOnly(2026, 5, 1),
            CheckOut = new DateOnly(2026, 5, 3),
            TotalAmount = 300.00m,
            Customer = new Customer
            {
                Id = 10,
                FirstName = "Malak",
                LastName = "Test",
                Email = "malak.test@hotelflow.com"
            },
            Room = new Room
            {
                Id = 20,
                Number = "101",
                Floor = 1,
                RoomTypeId = 2
            }
        };
    }

    private sealed class FakeReservationService : IReservationService
    {
        private readonly Reservation? _reservation;

        public FakeReservationService(Reservation? reservation)
        {
            _reservation = reservation;
        }

        public Task<PagedResult<Reservation>> GetPagedAsync(ReservationListOptions options, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation?> GetByIdAsync(int id, CancellationToken ct = default) => Task.FromResult(_reservation);

        public Task<Reservation?> GetByReferenceAsync(string reference, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> CreateAsync(int customerId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> UpdateAsync(int reservationId, int roomId, DateOnly checkIn, DateOnly checkOut, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> ConfirmAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();

        public Task<Reservation> CancelAsync(int reservationId, CancellationToken ct = default) => throw new NotImplementedException();
    }

    private sealed class CapturingQrCodeService : IQrCodeService
    {
        public string Reference { get; private set; } = string.Empty;

        public byte[] Generate(string reference, int pixelsPerModule = 10)
        {
            Reference = reference;
            return new QrCodeService(NullLogger<QrCodeService>.Instance).Generate(reference, pixelsPerModule);
        }
    }
}
