using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Street1).IsRequired().HasMaxLength(200);
        builder.Property(a => a.Street2).HasMaxLength(200);
        builder.Property(a => a.City).IsRequired().HasMaxLength(100);
        builder.Property(a => a.State).IsRequired().HasMaxLength(100);
        builder.Property(a => a.PostalCode).IsRequired().HasMaxLength(20);
        builder.Property(a => a.CountryCode).IsRequired().HasMaxLength(2);
        builder.Property(a => a.ContactName).IsRequired().HasMaxLength(150);
        builder.Property(a => a.CompanyName).HasMaxLength(150);
        builder.Property(a => a.Phone).IsRequired().HasMaxLength(20);
        builder.Property(a => a.Email).HasMaxLength(200);

        builder.HasIndex(a => new { a.City, a.CountryCode });

        builder.HasMany(a => a.ShippedParcels)
            .WithOne(p => p.ShipperAddress)
            .HasForeignKey(p => p.ShipperAddressId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(a => a.ReceivedParcels)
            .WithOne(p => p.RecipientAddress)
            .HasForeignKey(p => p.RecipientAddressId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
