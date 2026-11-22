using Hotel.Data.Configurations;
using Hotel.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Data;

public sealed class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<AppUser> AppUsers { get; set; } = null!;

    public DbSet<Customer> Customers { get; set; } = null!;

    public DbSet<RoomType> RoomTypes { get; set; } = null!;

    public DbSet<RoomTypeImage> RoomTypeImages { get; set; } = null!;

    public DbSet<Room> Rooms { get; set; } = null!;

    public DbSet<Reservation> Reservations { get; set; } = null!;

    public DbSet<Payment> Payments { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        if (Database.ProviderName == "Pomelo.EntityFrameworkCore.MySql")
        {
            modelBuilder.Entity<RoomTypeImage>()
                .Property(image => image.Content)
                .Metadata
                .SetColumnType("LONGBLOB");
        }
    }
}
