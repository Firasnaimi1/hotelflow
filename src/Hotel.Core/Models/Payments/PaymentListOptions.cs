#nullable enable

using System;
using Hotel.Core.Common;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Payments;

public class PaymentListOptions : ListOptions
{
    public int? ReservationId { get; set; }
    public PaymentMethod? Method { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}
