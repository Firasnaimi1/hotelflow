namespace Hotel.Web.ViewModels.Reservations;

public sealed class ReservationRowViewModel
{
    public int Id { get; set; }

    public string Reference { get; set; } = string.Empty;

    public DateOnly CheckIn { get; set; }

    public DateOnly CheckOut { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = string.Empty;

    public bool CanDownloadVoucher { get; set; }
}
