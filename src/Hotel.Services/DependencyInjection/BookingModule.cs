using Hotel.Core.Abstractions;
using Hotel.Services.Alerts;
using Hotel.Services.Dashboard;
using Hotel.Services.Payments;
using Hotel.Services.Reservations;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Services.DependencyInjection;

public static class BookingModule
{
    public static IServiceCollection AddBookingModule(this IServiceCollection services)
    {
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<ReferenceGenerator>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
