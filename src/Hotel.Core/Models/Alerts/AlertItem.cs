#nullable enable

using System;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Alerts;

public sealed record AlertItem(AlertType Type, string Message, int ReservationId, DateOnly Date);
