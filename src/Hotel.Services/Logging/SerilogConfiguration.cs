using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace Hotel.Services.Logging;

public static class SerilogConfiguration
{
    public static IHostBuilder UseHotelSerilog(this IHostBuilder builder, IConfiguration configuration)
    {
        LoggerConfiguration loggerConfiguration = new LoggerConfiguration();
        string? minimumLevel = configuration["Serilog:MinimumLevel:Default"] ?? configuration["Logging:LogLevel:Default"];
        if (Enum.TryParse<LogEventLevel>(minimumLevel, true, out LogEventLevel level))
        {
            loggerConfiguration.MinimumLevel.Is(level);
        }
        else
        {
            loggerConfiguration.MinimumLevel.Information();
        }

        Log.Logger = loggerConfiguration
            .WriteTo.File("logs/hotelflow-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        return builder.UseSerilog();
    }
}
