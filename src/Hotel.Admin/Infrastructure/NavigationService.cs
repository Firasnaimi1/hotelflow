using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Admin.Infrastructure;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _services;

    public NavigationService(IServiceProvider services)
    {
        _services = services;
    }

    public event Action<object>? Navigated;

    public void NavigateTo<TViewModel>()
    {
        object viewModel = _services.GetRequiredService(typeof(TViewModel));
        Navigated?.Invoke(viewModel);
    }
}
