#nullable enable

namespace Hotel.Core.Models.ImportExport;

public class ImportError
{
    public int RowNumber { get; set; }
    public string? Column { get; set; }
    public string Message { get; set; } = string.Empty;
}
