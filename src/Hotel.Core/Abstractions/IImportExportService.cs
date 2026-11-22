#nullable enable

using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Enums;
using Hotel.Core.Models.ImportExport;

namespace Hotel.Core.Abstractions;

public interface IImportExportService
{
    Task<byte[]> ExportAsync(ExportDataset dataset, ExportFormat format, CancellationToken ct = default);
    Task<ImportResult> ImportAsync(ImportDataset dataset, ExportFormat format, Stream content, CancellationToken ct = default);
}
