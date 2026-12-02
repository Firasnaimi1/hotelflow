using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Hotel.Services.Logging;

public static class SerilogConfiguration
{
    public static IHostBuilder UseHotelSerilog(this IHostBuilder builder, IConfiguration configuration)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File("logs/hotelflow-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        return builder.UseSerilog();
    }
}
