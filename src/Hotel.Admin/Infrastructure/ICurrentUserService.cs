using Hotel.Core.Entities;

namespace Hotel.Admin.Infrastructure;

public interface ICurrentUserService
{
    AppUser? CurrentUser { get; }

    void Set(AppUser user);

    void Clear();
}
