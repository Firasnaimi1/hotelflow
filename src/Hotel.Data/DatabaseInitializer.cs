using Hotel.Core.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public sealed class DatabaseInitializer
{
    private readonly AppDbContext _context;
    private readonly IAdminSeeder _seeder;

    public DatabaseInitializer(AppDbContext context, IAdminSeeder seeder)
    {
        _context = context;
        _seeder = seeder;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _context.Database.MigrateAsync(ct);
        await _seeder.SeedAsync(ct);
    }
}
