using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Services.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHotelServices(this IServiceCollection services)
    {
        services.AddUsersModule();
        services.AddCustomersRoomsModule();
        services.AddBookingModule();
        services.AddDocumentsModule();
        return services;
    }
}
