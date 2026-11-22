using Hotel.Core.Entities;

namespace Hotel.Admin.Infrastructure;

public sealed class CurrentUserService : ICurrentUserService
{
    public AppUser? CurrentUser { get; private set; }

    public void Set(AppUser user)
    {
        CurrentUser = user;
    }

    public void Clear()
    {
        CurrentUser = null;
    }
}
