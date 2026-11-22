#nullable enable

using System.Collections.Generic;

namespace Hotel.Core.Models.ImportExport;

public class ImportResult
{
    public int TotalRows { get; set; }
    public int ImportedRows { get; set; }
    public IReadOnlyList<ImportError> Errors { get; set; } = new List<ImportError>();
}
