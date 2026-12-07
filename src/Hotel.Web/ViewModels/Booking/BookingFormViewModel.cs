namespace Hotel.Web.ViewModels.Booking;

public sealed class BookingFormViewModel
{
    public int RoomId { get; set; }

    public DateOnly CheckIn { get; set; }

    public DateOnly CheckOut { get; set; }

    public string RoomNumber { get; set; } = string.Empty;

    public decimal PricePerNight { get; set; }

    public int TotalNights { get; set; }

    public decimal TotalAmount { get; set; }

    public string ErrorMessage { get; set; } = string.Empty;
}
