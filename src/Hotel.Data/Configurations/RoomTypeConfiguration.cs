using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Configurations;

public sealed class RoomTypeConfiguration : IEntityTypeConfiguration<RoomType>
{
    public void Configure(EntityTypeBuilder<RoomType> builder)
    {
        builder.HasIndex(roomType => roomType.Label).IsUnique();
        builder.Property(roomType => roomType.Label).IsRequired();
        builder.Property(roomType => roomType.PricePerNight).HasColumnType("decimal(10,2)");
    }
}
