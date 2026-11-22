using Hotel.Core.Common;

namespace Hotel.Admin.Infrastructure;

public interface INavigationService
{
    event Action<object>? Navigated;

    void NavigateTo<TViewModel>();
}
