#nullable enable

using Hotel.Core.Entities;

namespace Hotel.Core.Models.Auth;

public class AuthResult
{
    public bool Success { get; set; }
    public AppUser? User { get; set; }
    public string? Error { get; set; }
}
