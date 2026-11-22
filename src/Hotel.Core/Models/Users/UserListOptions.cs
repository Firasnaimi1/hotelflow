#nullable enable

using Hotel.Core.Common;
using Hotel.Core.Enums;

namespace Hotel.Core.Models.Users;

public class UserListOptions : ListOptions
{
    public UserRole? Role { get; set; }
    public bool? IsActive { get; set; }
}
