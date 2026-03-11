using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class ParcelContentItemConfiguration : IEntityTypeConfiguration<ParcelContentItem>
{
    public void Configure(EntityTypeBuilder<ParcelContentItem> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.HsCode).IsRequired().HasMaxLength(7);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(200);
        builder.Property(c => c.UnitValue).HasPrecision(12, 2);
        builder.Property(c => c.Weight).HasPrecision(10, 2);
        builder.Property(c => c.Currency).HasMaxLength(3);
        builder.Property(c => c.CountryOfOrigin).IsRequired().HasMaxLength(2);

        builder.HasIndex(c => c.ParcelId);
        builder.HasIndex(c => c.HsCode);
    }
}
