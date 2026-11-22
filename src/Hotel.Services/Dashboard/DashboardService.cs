using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Models.Accounts;
using Hotel.Core.Models.Alerts;
using Hotel.Core.Models.Auth;
using Hotel.Core.Models.Customers;
using Hotel.Core.Models.Dashboard;
using Hotel.Core.Models.Email;
using Hotel.Core.Models.ImportExport;
using Hotel.Core.Models.Payments;
using Hotel.Core.Models.Reservations;
using Hotel.Core.Models.Rooms;
using Hotel.Core.Models.Settings;
using Hotel.Core.Models.Users;

namespace Hotel.Services.Dashboard;

public class DashboardService : IDashboardService
{
    public DashboardService()
    {
    }

    public Task<DashboardStats> GetStatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default) => throw new NotImplementedException();
}
