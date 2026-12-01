using Hotel.Core.Abstractions;
using Hotel.Services.Auth;
using Hotel.Services.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Services.DependencyInjection;

public static class UsersModule
{
    public static IServiceCollection AddUsersModule(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPasswordService, BcryptPasswordService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminSeeder, AdminSeeder>();
        return services;
    }

    public static IServiceCollection AddUsersModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddUsersModule();
    }
}
