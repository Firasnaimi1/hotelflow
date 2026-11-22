using Hotel.Core.Abstractions;

namespace Hotel.Services.Auth;

public class AdminSeeder : IAdminSeeder
{
    public AdminSeeder()
    {
    }

    public Task SeedAsync(CancellationToken ct = default) => throw new NotImplementedException();
}
