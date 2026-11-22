#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hotel.Core.Models.Alerts;

namespace Hotel.Core.Abstractions;

public interface IAlertService
{
    Task<IReadOnlyList<AlertItem>> GetAlertsAsync(DateOnly today, CancellationToken ct = default);
}
