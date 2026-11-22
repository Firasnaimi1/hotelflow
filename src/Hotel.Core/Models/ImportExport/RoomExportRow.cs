#nullable enable

using Hotel.Core.Enums;

namespace Hotel.Core.Models.ImportExport;

public class RoomExportRow
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public string RoomTypeLabel { get; set; } = string.Empty;
    public decimal PricePerNight { get; set; }
    public RoomStatus Status { get; set; }
}
