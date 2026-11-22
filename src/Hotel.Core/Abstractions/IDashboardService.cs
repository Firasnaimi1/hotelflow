#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Models.Dashboard;

namespace Hotel.Core.Abstractions;

public interface IDashboardService
{
    Task<DashboardStats> GetStatsAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
}
