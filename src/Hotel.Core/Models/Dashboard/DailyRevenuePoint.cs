#nullable enable

using System;

namespace Hotel.Core.Models.Dashboard;

public class DailyRevenuePoint
{
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
}
