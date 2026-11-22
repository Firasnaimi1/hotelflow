#nullable enable

using System;

namespace Hotel.Core.Models.Dashboard;

public class DailyCountPoint
{
    public DateOnly Date { get; set; }
    public int Count { get; set; }
}
