namespace Hotel.Web.ViewModels.Booking;

public sealed class BookingConfirmationViewModel
{
    public string Reference { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public DateOnly CheckIn { get; set; }

    public DateOnly CheckOut { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string VoucherDownloadUrl { get; set; } = string.Empty;

    public string ErrorMessage { get; set; } = string.Empty;
}
