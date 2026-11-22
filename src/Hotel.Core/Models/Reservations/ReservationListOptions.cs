#nullable enable

using System;
using Hotel.Core.Common;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Reservations;

public class ReservationListOptions : ListOptions
{
    public ReservationStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? CustomerId { get; set; }
}
