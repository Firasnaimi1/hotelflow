using Hotel.Core.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.ViewModels.Reservations;

public sealed class MyReservationsViewModel
{
    [FromQuery(Name = "search")]
    public string? SearchText { get; set; }

    public ReservationStatus? Status { get; set; }

    public string? SortBy { get; set; }

    public bool Desc { get; set; }

    public int Page { get; set; } = 1;

    public int TotalCount { get; set; }

    public int TotalPages { get; set; }

    public IReadOnlyList<ReservationRowViewModel> Items { get; set; } = Array.Empty<ReservationRowViewModel>();

    public string ErrorMessage { get; set; } = string.Empty;
}
