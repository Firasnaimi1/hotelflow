using System.Security.Claims;
using Hotel.Core.Abstractions;
using Hotel.Core.Common;
using Hotel.Core.Entities;
using Hotel.Core.Enums;
using Hotel.Core.Models.Reservations;
using Hotel.Web.ViewModels.Reservations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public sealed class MyReservationsController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly ICustomerAccountService _customerAccountService;

    public MyReservationsController(IReservationService reservationService, ICustomerAccountService customerAccountService)
    {
        _reservationService = reservationService;
        _customerAccountService = customerAccountService;
    }

    [HttpGet("/MyReservations")]
    public async Task<IActionResult> Index(MyReservationsViewModel model)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Challenge();
        }

        int? customerId = await _customerAccountService.GetCustomerIdAsync(identityUserId, ct);
        if (customerId is null)
        {
            return Forbid();
        }

        ReservationListOptions options = new()
        {
            Search = model.SearchText,
            Status = model.Status,
            SortBy = model.SortBy,
            SortDescending = model.Desc,
            Page = model.Page,
            CustomerId = customerId.Value
        };

        PagedResult<Reservation> result = await _reservationService.GetPagedAsync(options, ct);

        model.TotalCount = result.TotalCount;
        model.TotalPages = result.TotalPages;
        model.Items = result.Items.Select(reservation => new ReservationRowViewModel
        {
            Id = reservation.Id,
            Reference = reservation.Reference,
            CheckIn = reservation.CheckIn,
            CheckOut = reservation.CheckOut,
            TotalAmount = reservation.TotalAmount,
            Status = reservation.Status.ToString(),
            CanDownloadVoucher = reservation.Status == ReservationStatus.Confirmed || reservation.Status == ReservationStatus.Completed
        }).ToList();

        return View(model);
    }
}
