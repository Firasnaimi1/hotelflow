using System.Security.Claims;
using Hotel.Core.Abstractions;
using Hotel.Core.Entities;
using Hotel.Core.Exceptions;
using Hotel.Core.Models.Accounts;
using Hotel.Core.Models.Email;
using Hotel.Web.ViewModels.Booking;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Hotel.Web.Controllers;

[Authorize]
public sealed class BookingController : Controller
{
    private readonly IReservationService _reservationService;
    private readonly ICustomerAccountService _customerAccountService;
    private readonly IRoomService _roomService;
    private readonly IRoomTypeService _roomTypeService;
    private readonly IEmailService _emailService;
    private readonly IPdfService _pdfService;
    private readonly ILogger<BookingController> _logger;

    public BookingController(
        IReservationService reservationService,
        ICustomerAccountService customerAccountService,
        IRoomService roomService,
        IRoomTypeService roomTypeService,
        IEmailService emailService,
        IPdfService pdfService,
        ILogger<BookingController> logger)
    {
        _reservationService = reservationService;
        _customerAccountService = customerAccountService;
        _roomService = roomService;
        _roomTypeService = roomTypeService;
        _emailService = emailService;
        _pdfService = pdfService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        Room? room = await _roomService.GetByIdAsync(roomId, ct);
        if (room is null)
        {
            return NotFound();
        }

        RoomType? roomType = await _roomTypeService.GetByIdAsync(room.RoomTypeId, ct);
        int totalNights = checkOut.DayNumber - checkIn.DayNumber;
        if (totalNights < 0)
        {
            totalNights = 0;
        }

        decimal pricePerNight = roomType?.PricePerNight ?? 0m;
        BookingFormViewModel model = new()
        {
            RoomId = room.Id,
            CheckIn = checkIn,
            CheckOut = checkOut,
            RoomNumber = room.Number,
            PricePerNight = pricePerNight,
            TotalNights = totalNights,
            TotalAmount = pricePerNight * totalNights
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        CancellationToken ct = HttpContext.RequestAborted;
        if (!ModelState.IsValid)
        {
            Room? invalidRoom = await _roomService.GetByIdAsync(model.RoomId, ct);
            if (invalidRoom is null)
            {
                return NotFound();
            }

            RoomType? invalidRoomType = await _roomTypeService.GetByIdAsync(invalidRoom.RoomTypeId, ct);
            int invalidTotalNights = model.CheckOut.DayNumber - model.CheckIn.DayNumber;
            if (invalidTotalNights < 0)
            {
                invalidTotalNights = 0;
            }

            decimal invalidPricePerNight = invalidRoomType?.PricePerNight ?? 0m;
            model.RoomNumber = invalidRoom.Number;
            model.PricePerNight = invalidPricePerNight;
            model.TotalNights = invalidTotalNights;
            model.TotalAmount = invalidPricePerNight * invalidTotalNights;
            return View(model);
        }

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

        try
        {
            Reservation reservation = await _reservationService.CreateAsync(customerId.Value, model.RoomId, model.CheckIn, model.CheckOut, ct);
            if (TempData is not null)
            {
                TempData["SendConfirmationEmail"] = true;
            }
            return RedirectToAction(nameof(Confirmation), new { reference = reservation.Reference });
        }
        catch (ReservationConflictException)
        {
            Room? room = await _roomService.GetByIdAsync(model.RoomId, ct);
            if (room is null)
            {
                return NotFound();
            }

            RoomType? roomType = await _roomTypeService.GetByIdAsync(room.RoomTypeId, ct);
            int totalNights = model.CheckOut.DayNumber - model.CheckIn.DayNumber;
            if (totalNights < 0)
            {
                totalNights = 0;
            }

            decimal pricePerNight = roomType?.PricePerNight ?? 0m;
            model.RoomNumber = room.Number;
            model.PricePerNight = pricePerNight;
            model.TotalNights = totalNights;
            model.TotalAmount = pricePerNight * totalNights;
            model.ErrorMessage = "Dates indisponibles.";
            return View(model);
        }
    }

    [HttpGet("/Booking/Confirmation/{reference}")]
    public async Task<IActionResult> Confirmation(string reference)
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

        if (TempData.Remove("SendConfirmationEmail"))
        {
            await SendConfirmationEmailAsync(reservation, ct);
        }

        CustomerProfile? profile = await _customerAccountService.GetProfileAsync(identityUserId, ct);
        Room? room = await _roomService.GetByIdAsync(reservation.RoomId, ct);

        BookingConfirmationViewModel model = new()
        {
            Reference = reservation.Reference,
            CustomerEmail = profile?.Email ?? string.Empty,
            CheckIn = reservation.CheckIn,
            CheckOut = reservation.CheckOut,
            RoomNumber = room?.Number ?? string.Empty,
            TotalAmount = reservation.TotalAmount,
            VoucherDownloadUrl = "/Voucher/Download/" + reservation.Reference,
            ErrorMessage = string.Empty
        };

        return View(model);
    }

    private async Task SendConfirmationEmailAsync(Reservation reservation, CancellationToken ct = default)
    {
        string? identityUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        CustomerProfile? profile = null;
        if (!string.IsNullOrWhiteSpace(identityUserId))
        {
            profile = await _customerAccountService.GetProfileAsync(identityUserId, ct);
        }

        string customerEmail = profile?.Email ?? string.Empty;
        byte[] pdf = await _pdfService.GenerateReservationVoucherAsync(reservation.Id, ct);
        EmailAttachment attachment = new(reservation.Reference + ".pdf", pdf, "application/pdf");
        string subject = "Confirmation de votre réservation " + reservation.Reference;
        string body = "Votre réservation " + reservation.Reference + " a bien été confirmée.";
        await _emailService.SendAsync(customerEmail, subject, body, attachment, ct);
    }
}
