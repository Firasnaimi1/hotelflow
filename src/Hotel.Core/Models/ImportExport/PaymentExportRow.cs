#nullable enable

using System;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.ImportExport;

public class PaymentExportRow
{
    public int Id { get; set; }
    public string ReservationReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public DateTime PaidAt { get; set; }
    public string? Note { get; set; }
}
