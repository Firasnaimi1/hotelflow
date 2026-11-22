using Hotel.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hotel.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasIndex(customer => customer.Email).IsUnique();
        builder.HasIndex(customer => customer.IdentityUserId).IsUnique();
        builder.Property(customer => customer.FirstName).IsRequired();
        builder.Property(customer => customer.LastName).IsRequired();
        builder.Property(customer => customer.Email).IsRequired();
        builder.Property(customer => customer.Phone).IsRequired();
        builder.Property(customer => customer.IdentityUserId).IsRequired();
    }
}
