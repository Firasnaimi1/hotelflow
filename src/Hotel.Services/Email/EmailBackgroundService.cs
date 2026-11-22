using Microsoft.Extensions.Hosting;

namespace Hotel.Services.Email;

public sealed class EmailBackgroundService : BackgroundService
{
    public EmailBackgroundService()
    {
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
