using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Configurations;

public sealed class RoomTypeImageConfiguration : IEntityTypeConfiguration<RoomTypeImage>
{
    public void Configure(EntityTypeBuilder<RoomTypeImage> builder)
    {
        builder.Property(image => image.Content).HasMaxLength(2 * 1024 * 1024).IsRequired();
        builder.Property(image => image.FileName).IsRequired();
        builder.Property(image => image.ContentType).IsRequired();
    }
}
