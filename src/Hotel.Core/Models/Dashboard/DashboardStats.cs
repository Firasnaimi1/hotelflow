#nullable enable

using System.Collections.Generic;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Dashboard;

public class DashboardStats
{
    public int TotalReservations { get; set; }
    public int ConfirmedReservations { get; set; }
    public int CancelledReservations { get; set; }
    public int PendingReservations { get; set; }
    public decimal TotalRevenue { get; set; }
    public int OccupiedRoomsToday { get; set; }
    public int TotalRooms { get; set; }
    public double OccupancyRate { get; set; }
    public List<DailyCountPoint> ReservationsPerDay { get; set; } = new List<DailyCountPoint>();
    public List<DailyRevenuePoint> RevenuePerDay { get; set; } = new List<DailyRevenuePoint>();
    public Dictionary<ReservationStatus, int> ReservationsByStatus { get; set; } = new Dictionary<ReservationStatus, int>();
}
