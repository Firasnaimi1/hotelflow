#nullable enable

using System;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.ImportExport;

public class UserExportRow
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
