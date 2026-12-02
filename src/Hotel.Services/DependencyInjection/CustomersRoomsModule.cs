using Hotel.Core.Abstractions;
using Hotel.Services.Availability;
using Hotel.Services.Customers;
using Hotel.Services.Email;
using Hotel.Services.Rooms;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Services.DependencyInjection;

public static class CustomersRoomsModule
{
    public static IServiceCollection AddCustomersRoomsModule(this IServiceCollection services)
    {
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IRoomTypeService, RoomTypeService>();
        services.AddScoped<IRoomTypeImageService, RoomTypeImageService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddSingleton<EmailQueue>();
        services.AddHostedService<EmailBackgroundService>();
        return services;
    }
}
