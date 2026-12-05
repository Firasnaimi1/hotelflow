using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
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

    public async Task<ImportResult> ImportAsync(ImportDataset dataset, ExportFormat format, Stream stream, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!Enum.IsDefined(typeof(ImportDataset), dataset))
        {
            throw new ArgumentException("Unknown import dataset.", nameof(dataset));
        }

        if (format is not (ExportFormat.Csv or ExportFormat.Excel))
        {
            throw new ArgumentException("Unknown export format.", nameof(format));
        }

        ct.ThrowIfCancellationRequested();

        if (stream.CanSeek && stream.Length == 0)
        {
            return new ImportResult();
        }

        List<ImportRow> rows = format switch
        {
            ExportFormat.Csv => ReadCsvRows(stream),
            ExportFormat.Excel => ReadExcelRows(stream),
            _ => throw new ArgumentException("Unknown export format.", nameof(format))
        };

        return dataset switch
        {
            ImportDataset.Customers => await ImportCustomersAsync(rows, ct),
            ImportDataset.Rooms => await ImportRoomsAsync(rows, ct),
            _ => throw new ArgumentException("Unknown import dataset.", nameof(dataset))
        };
    }

    private static List<ImportRow> ReadCsvRows(Stream stream)
    {
        using StreamReader reader = new(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        using CsvReader csv = new(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            DetectColumnCountChanges = false,
            MissingFieldFound = null,
            BadDataFound = null
        });

        List<ImportRow> rows = new();
        if (!csv.Read())
        {
            return rows;
        }

        csv.ReadHeader();
        string[] headers = csv.HeaderRecord ?? [];
        while (csv.Read())
        {
            string[] record = csv.Parser.Record ?? [];
            string[] values = new string[headers.Length];
            for (int index = 0; index < headers.Length; index++)
            {
                values[index] = index < record.Length ? record[index] : string.Empty;
            }

            AddRow(rows, csv.Parser.Row, headers, values);
        }

        return rows;
    }

    private static List<ImportRow> ReadExcelRows(Stream stream)
    {
        using ClosedXML.Excel.XLWorkbook workbook = new(stream);
        ClosedXML.Excel.IXLWorksheet? worksheet = workbook.Worksheets.FirstOrDefault();
        List<ImportRow> rows = new();
        if (worksheet is null)
        {
            return rows;
        }

        ClosedXML.Excel.IXLRange? usedRange = worksheet.RangeUsed();
        if (usedRange is null)
        {
            return rows;
        }

        int firstRow = usedRange.FirstRow().RowNumber();
        int lastRow = usedRange.LastRow().RowNumber();
        int firstColumn = usedRange.FirstColumn().ColumnNumber();
        int lastColumn = usedRange.LastColumn().ColumnNumber();

        string[] headers = new string[lastColumn - firstColumn + 1];
        for (int column = firstColumn; column <= lastColumn; column++)
        {
            headers[column - firstColumn] = worksheet.Cell(firstRow, column).GetFormattedString().Trim();
        }

        for (int row = firstRow + 1; row <= lastRow; row++)
        {
            string[] values = new string[headers.Length];
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                values[column - firstColumn] = worksheet.Cell(row, column).GetFormattedString().Trim();
            }

            AddRow(rows, row, headers, values);
        }

        return rows;
    }

    private static void AddRow(List<ImportRow> rows, int rowNumber, string[] headers, string[] values)
    {
        Dictionary<string, string> fields = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < headers.Length; index++)
        {
            string header = headers[index].Trim();
            if (header.Length > 0)
            {
                fields[header] = index < values.Length ? values[index].Trim() : string.Empty;
            }
        }

        if (fields.Values.All(string.IsNullOrWhiteSpace))
        {
            return;
        }

        rows.Add(new ImportRow(rowNumber, fields));
    }

    private async Task<ImportResult> ImportCustomersAsync(List<ImportRow> rows, CancellationToken ct)
    {
        HashSet<string> existingEmails = (await _db.Customers.AsNoTracking().Select(customer => customer.Email).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<ImportError> errors = new();
        List<Customer> customers = new();

        foreach (ImportRow row in rows)
        {
            ct.ThrowIfCancellationRequested();
            string firstName = GetField(row, "FirstName");
            string lastName = GetField(row, "LastName");
            string email = GetField(row, "Email");
            string phone = GetField(row, "Phone");
            string identityUserId = GetField(row, "IdentityUserId");
            string createdAtText = GetField(row, "CreatedAt");

            if (string.IsNullOrWhiteSpace(firstName))
            {
                errors.Add(CreateError(row, "FirstName", "FirstName is required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(lastName))
            {
                errors.Add(CreateError(row, "LastName", "LastName is required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                errors.Add(CreateError(row, "Email", "Email is required."));
                continue;
            }

            if (!email.Contains('@'))
            {
                errors.Add(CreateError(row, "Email", "Email is invalid."));
                continue;
            }

            if (existingEmails.Contains(email))
            {
                errors.Add(CreateError(row, "Email", "Email already exists."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(phone))
            {
                errors.Add(CreateError(row, "Phone", "Phone is required."));
                continue;
            }

            if (string.IsNullOrWhiteSpace(identityUserId))
            {
                errors.Add(CreateError(row, "IdentityUserId", "IdentityUserId is required."));
                continue;
            }

            if (!DateTime.TryParse(createdAtText, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime createdAt))
            {
                errors.Add(CreateError(row, "CreatedAt", "CreatedAt is invalid."));
                continue;
            }

            customers.Add(new Customer
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Phone = phone,
                Address = GetField(row, "Address"),
                IdentityUserId = identityUserId,
                CreatedAt = createdAt
            });
            existingEmails.Add(email);
        }

        if (customers.Count > 0)
        {
            _db.Customers.AddRange(customers);
            await _db.SaveChangesAsync(ct);
        }

        return new ImportResult
        {
            TotalRows = rows.Count,
            ImportedRows = customers.Count,
            Errors = errors
        };
    }

    private async Task<ImportResult> ImportRoomsAsync(List<ImportRow> rows, CancellationToken ct)
    {
        HashSet<string> existingNumbers = (await _db.Rooms.AsNoTracking().Select(room => room.Number).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        HashSet<int> roomTypeIds = (await _db.RoomTypes.AsNoTracking().Select(roomType => roomType.Id).ToListAsync(ct)).ToHashSet();
        List<ImportError> errors = new();
        List<Room> rooms = new();

        foreach (ImportRow row in rows)
        {
            ct.ThrowIfCancellationRequested();
            string number = GetField(row, "Number");
            string floorText = GetField(row, "Floor");
            string roomTypeIdText = GetField(row, "RoomTypeId");
            string statusText = GetField(row, "Status");

            if (string.IsNullOrWhiteSpace(number))
            {
                errors.Add(CreateError(row, "Number", "Number is required."));
                continue;
            }

            if (existingNumbers.Contains(number))
            {
                errors.Add(CreateError(row, "Number", "Number already exists."));
                continue;
            }

            if (!int.TryParse(floorText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int floor))
            {
                errors.Add(CreateError(row, "Floor", "Floor is invalid."));
                continue;
            }

            if (!int.TryParse(roomTypeIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int roomTypeId))
            {
                errors.Add(CreateError(row, "RoomTypeId", "RoomTypeId is invalid."));
                continue;
            }

            if (!roomTypeIds.Contains(roomTypeId))
            {
                errors.Add(CreateError(row, "RoomTypeId", "RoomTypeId does not exist."));
                continue;
            }

            if (!Enum.TryParse(statusText, ignoreCase: true, out RoomStatus status))
            {
                errors.Add(CreateError(row, "Status", "Status is invalid."));
                continue;
            }

            rooms.Add(new Room
            {
                Number = number,
                Floor = floor,
                RoomTypeId = roomTypeId,
                Status = status
            });
            existingNumbers.Add(number);
        }

        if (rooms.Count > 0)
        {
            _db.Rooms.AddRange(rooms);
            await _db.SaveChangesAsync(ct);
        }

        return new ImportResult
        {
            TotalRows = rows.Count,
            ImportedRows = rooms.Count,
            Errors = errors
        };
    }

    private static string GetField(ImportRow row, string column)
    {
        return row.Fields.TryGetValue(column, out string? value) ? value.Trim() : string.Empty;
    }

    private static ImportError CreateError(ImportRow row, string column, string message)
    {
        return new ImportError
        {
            RowNumber = row.RowNumber,
            Column = column,
            Message = message
        };
    }

    private sealed record ImportRow(int RowNumber, Dictionary<string, string> Fields);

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
