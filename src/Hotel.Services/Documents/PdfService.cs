using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Microsoft.Extensions.Logging;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Hotel.Services.Documents;

public class PdfService : IPdfService
{
    private readonly IReservationService _reservationService;
    private readonly IQrCodeService _qrCodeService;
    private readonly ILogger<PdfService> _logger;

    static PdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public PdfService(IReservationService reservationService, IQrCodeService qrCodeService, ILogger<PdfService> logger)
    {
        _reservationService = reservationService;
        _qrCodeService = qrCodeService;
        _logger = logger;
    }

    public async Task<byte[]> GenerateReservationVoucherAsync(int reservationId, CancellationToken ct = default)
    {
        Reservation? reservation = await _reservationService.GetByIdAsync(reservationId, ct);
        if (reservation is null)
        {
            throw new KeyNotFoundException($"Reservation {reservationId} was not found.");
        }

        byte[] qrCode = _qrCodeService.Generate(reservation.Reference);
        string customerName = string.Join(" ", new[] { reservation.Customer.FirstName, reservation.Customer.LastName }.Where(value => !string.IsNullOrWhiteSpace(value)));
        string roomNumber = reservation.Room.Number;
        string checkIn = reservation.CheckIn.ToString("dd/MM/yyyy");
        string checkOut = reservation.CheckOut.ToString("dd/MM/yyyy");
        string totalAmount = reservation.TotalAmount.ToString("0.00");

        Document document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(40);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(12));
                page.Content().Column(column =>
                {
                    column.Spacing(10);
                    column.Item().Text("Bon de réservation").FontSize(20).SemiBold();
                    column.Item().Text($"Référence : {reservation.Reference}");
                    column.Item().Text($"Client : {customerName}");
                    column.Item().Text($"Chambre : {roomNumber}");
                    column.Item().Text($"Arrivée : {checkIn}");
                    column.Item().Text($"Départ : {checkOut}");
                    column.Item().Text($"Montant total : {totalAmount} MAD");
                    column.Item().Image(qrCode).FitWidth();
                });
            });
        });

        return document.GeneratePdf();
    }
}
