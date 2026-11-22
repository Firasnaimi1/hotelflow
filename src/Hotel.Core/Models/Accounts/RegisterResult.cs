#nullable enable

using System.Collections.Generic;

namespace Hotel.Core.Models.Accounts;

public class RegisterResult
{
    public bool Succeeded { get; set; }
    public IReadOnlyList<string> Errors { get; set; } = new List<string>();
    public int? CustomerId { get; set; }
}
