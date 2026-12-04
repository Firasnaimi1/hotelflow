using System.Globalization;
using System.Text;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.ImportExport;
using Hotel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hotel.Services.ImportExport;

public class ImportExportService : IImportExportService
{
    private readonly AppDbContext _db;
    private readonly ILogger<ImportExportService> _logger;

    public ImportExportService(AppDbContext db, ILogger<ImportExportService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<byte[]> ExportAsync(ExportDataset dataset, ExportFormat format, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        return dataset switch
        {
            ExportDataset.Users => await ExportUsersAsync(format, ct),
            ExportDataset.Customers => await ExportCustomersAsync(format, ct),
            ExportDataset.Rooms => await ExportRoomsAsync(format, ct),
            ExportDataset.Reservations => await ExportReservationsAsync(format, ct),
            ExportDataset.Payments => await ExportPaymentsAsync(format, ct),
            _ => throw new ArgumentOutOfRangeException(nameof(dataset))
        };
    }

    public Task<ImportResult> ImportAsync(ImportDataset dataset, ExportFormat format, Stream content, CancellationToken ct = default)
    {
        return Task.FromResult(new ImportResult());
    }

    private async Task<byte[]> ExportUsersAsync(ExportFormat format, CancellationToken ct)
    {
        string[] headers = ["Id", "Email", "FullName", "Role", "IsActive"];
        List<string[]> rows = new();
        await foreach (var user in _db.AppUsers.AsNoTracking().OrderBy(u => u.Id).Select(u => new { u.Id, u.Email, u.FullName, u.Role, u.IsActive }).AsAsyncEnumerable().WithCancellation(ct))
        {
            rows.Add([user.Id.ToString(CultureInfo.InvariantCulture), user.Email, user.FullName, user.Role.ToString(), user.IsActive ? "true" : "false"]);
        }

        return Write(format, headers, rows);
    }

    private async Task<byte[]> ExportCustomersAsync(ExportFormat format, CancellationToken ct)
    {
        string[] headers = ["Id", "FirstName", "LastName", "Email", "Phone", "Address", "IdentityUserId", "CreatedAt"];
        List<string[]> rows = new();
        await foreach (var customer in _db.Customers.AsNoTracking().OrderBy(c => c.Id).Select(c => new { c.Id, c.FirstName, c.LastName, c.Email, c.Phone, c.Address, c.IdentityUserId, c.CreatedAt }).AsAsyncEnumerable().WithCancellation(ct))
        {
            rows.Add([customer.Id.ToString(CultureInfo.InvariantCulture), customer.FirstName, customer.LastName, customer.Email, customer.Phone, customer.Address, customer.IdentityUserId ?? string.Empty, customer.CreatedAt.ToString("O", CultureInfo.InvariantCulture)]);
        }

        return Write(format, headers, rows);
    }

    private async Task<byte[]> ExportRoomsAsync(ExportFormat format, CancellationToken ct)
    {
        string[] headers = ["Id", "Number", "Floor", "RoomTypeId", "Status"];
        List<string[]> rows = new();
        await foreach (var room in _db.Rooms.AsNoTracking().OrderBy(r => r.Id).Select(r => new { r.Id, r.Number, r.Floor, r.RoomTypeId, r.Status }).AsAsyncEnumerable().WithCancellation(ct))
        {
            rows.Add([room.Id.ToString(CultureInfo.InvariantCulture), room.Number, room.Floor.ToString(CultureInfo.InvariantCulture), room.RoomTypeId.ToString(CultureInfo.InvariantCulture), room.Status.ToString()]);
        }

        return Write(format, headers, rows);
    }

    private async Task<byte[]> ExportReservationsAsync(ExportFormat format, CancellationToken ct)
    {
        string[] headers = ["Id", "Reference", "CustomerId", "RoomId", "CheckIn", "CheckOut", "TotalAmount", "Status", "CreatedAt", "ConfirmedAt", "CancelledAt"];
        List<string[]> rows = new();
        await foreach (var reservation in _db.Reservations.AsNoTracking().OrderBy(r => r.Id).Select(r => new { r.Id, r.Reference, r.CustomerId, r.RoomId, r.CheckIn, r.CheckOut, r.TotalAmount, r.Status, r.CreatedAt, r.ConfirmedAt, r.CancelledAt }).AsAsyncEnumerable().WithCancellation(ct))
        {
            rows.Add([
                reservation.Id.ToString(CultureInfo.InvariantCulture),
                reservation.Reference,
                reservation.CustomerId.ToString(CultureInfo.InvariantCulture),
                reservation.RoomId.ToString(CultureInfo.InvariantCulture),
                reservation.CheckIn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                reservation.CheckOut.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                reservation.TotalAmount.ToString(CultureInfo.InvariantCulture),
                reservation.Status.ToString(),
                reservation.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                reservation.ConfirmedAt?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty,
                reservation.CancelledAt?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty
            ]);
        }

        return Write(format, headers, rows);
    }

    private async Task<byte[]> ExportPaymentsAsync(ExportFormat format, CancellationToken ct)
    {
        string[] headers = ["Id", "ReservationId", "Amount", "Method", "PaidAt", "Note"];
        List<string[]> rows = new();
        await foreach (var payment in _db.Payments.AsNoTracking().OrderBy(p => p.Id).Select(p => new { p.Id, p.ReservationId, p.Amount, p.Method, p.PaidAt, p.Note }).AsAsyncEnumerable().WithCancellation(ct))
        {
            rows.Add([
                payment.Id.ToString(CultureInfo.InvariantCulture),
                payment.ReservationId.ToString(CultureInfo.InvariantCulture),
                payment.Amount.ToString(CultureInfo.InvariantCulture),
                payment.Method.ToString(),
                payment.PaidAt.ToString("O", CultureInfo.InvariantCulture),
                payment.Note ?? string.Empty
            ]);
        }

        return Write(format, headers, rows);
    }

    private static byte[] Write(ExportFormat format, string[] headers, List<string[]> rows)
    {
        return format switch
        {
            ExportFormat.Csv => WriteCsv(headers, rows),
            ExportFormat.Excel => WriteExcel(headers, rows),
            _ => throw new ArgumentOutOfRangeException(nameof(format))
        };
    }

    private static byte[] WriteCsv(string[] headers, List<string[]> rows)
    {
        using MemoryStream stream = new();
        using (StreamWriter writer = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), leaveOpen: true))
        {
            writer.WriteLine(string.Join(",", headers.Select(EscapeCsv)));
            foreach (string[] row in rows)
            {
                writer.WriteLine(string.Join(",", row.Select(EscapeCsv)));
            }
        }

        return stream.ToArray();
    }

    private static byte[] WriteExcel(string[] headers, List<string[]> rows)
    {
        using ClosedXML.Excel.XLWorkbook workbook = new();
        ClosedXML.Excel.IXLWorksheet worksheet = workbook.Worksheets.Add("Export");
        for (int i = 0; i < headers.Length; i++)
        {
            worksheet.Cell(1, i + 1).Value = headers[i];
        }

        for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
        {
            string[] row = rows[rowIndex];
            for (int columnIndex = 0; columnIndex < row.Length; columnIndex++)
            {
                worksheet.Cell(rowIndex + 2, columnIndex + 1).Value = row[columnIndex];
            }
        }

        using MemoryStream stream = new();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }
}
