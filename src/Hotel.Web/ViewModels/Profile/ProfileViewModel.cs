namespace Hotel.Web.ViewModels.Profile;

public sealed class ProfileViewModel
{
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}
