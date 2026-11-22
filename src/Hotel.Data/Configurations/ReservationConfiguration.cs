using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Configurations;

public sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.HasIndex(reservation => reservation.Reference).IsUnique();
        builder.Property(reservation => reservation.Reference).IsRequired();
        builder.Property(reservation => reservation.TotalAmount).HasColumnType("decimal(10,2)");
        builder.HasIndex(reservation => new { reservation.RoomId, reservation.CheckIn, reservation.CheckOut });

        builder.HasOne(reservation => reservation.Customer)
            .WithMany()
            .HasForeignKey(reservation => reservation.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(reservation => reservation.Room)
            .WithMany()
            .HasForeignKey(reservation => reservation.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(reservation => reservation.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
