using Hotel.Core.Abstractions;
using Hotel.Core.Enums;
using Hotel.Core.Models.Accounts;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Auth;
using Hotel.Core.Models.Customers;
using Hotel.Core.Models.Dashboard;
using Hotel.Core.Models.Email;
using Hotel.Core.Models.ImportExport;
using Hotel.Core.Models.Payments;
using Hotel.Core.Models.Reservations;
using Hotel.Core.Models.Rooms;
using Hotel.Core.Models.Settings;
using Hotel.Core.Models.Users;

namespace Hotel.Services.ImportExport;

public class ImportExportService : IImportExportService
{
    public ImportExportService()
    {
    }

    public Task<byte[]> ExportAsync(ExportDataset dataset, ExportFormat format, CancellationToken ct = default) => throw new NotImplementedException();

    public Task<ImportResult> ImportAsync(ImportDataset dataset, ExportFormat format, Stream content, CancellationToken ct = default) => throw new NotImplementedException();
}
