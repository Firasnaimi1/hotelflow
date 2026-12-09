using System.Security.Claims;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel.Web.Controllers;

[Authorize]
public sealed class VoucherController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly ICustomerAccountService _customerAccountService;
    private readonly IPdfService _pdfService;

    public VoucherController(IReservationService reservationService, ICustomerAccountService customerAccountService, IPdfService pdfService)
    {
        _reservationService = reservationService;
        _customerAccountService = customerAccountService;
        _pdfService = pdfService;
    }

    [HttpGet("/Voucher/Download/{reference}")]
    public async Task<IActionResult> Download(string reference)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        Reservation? reservation = await _reservationService.GetByReferenceAsync(reference, ct);
        if (reservation is null)
        {
            return NotFound();
        }

        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(identityUserId))
        {
            return Challenge();
        }

        int? customerId = await _customerAccountService.GetCustomerIdAsync(identityUserId, ct);
        if (customerId is null || reservation.CustomerId != customerId.Value)
        {
            return Forbid();
        }

        byte[] bytes = await _pdfService.GenerateReservationVoucherAsync(reservation.Id, ct);
        return File(bytes, "application/pdf", reference + ".pdf");
    }
}
