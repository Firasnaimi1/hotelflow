#nullable enable

using System;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.ImportExport;

public class ReservationExportRow
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string RoomNumber { get; set; } = string.Empty;
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal TotalAmount { get; set; }
    public ReservationStatus Status { get; set; }
}
