using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Configurations;

public sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.HasIndex(user => user.Email).IsUnique();
        builder.Property(user => user.Email).IsRequired();
        builder.Property(user => user.FullName).IsRequired();
        builder.Property(user => user.PasswordHash).IsRequired();
    }
}
