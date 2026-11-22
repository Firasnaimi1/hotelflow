#nullable enable

using System;
using System.Collections.Generic;
using Hotel.Core.Enums;

namespace Hotel.Core.Entities;

public class Reservation
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public int RoomId { get; set; }
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal TotalAmount { get; set; }
    public ReservationStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Customer Customer { get; set; } = new Customer();
    public Room Room { get; set; } = new Room();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
