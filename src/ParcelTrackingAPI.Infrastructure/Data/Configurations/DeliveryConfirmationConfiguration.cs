using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class DeliveryConfirmationConfiguration : IEntityTypeConfiguration<DeliveryConfirmation>
{
    public void Configure(EntityTypeBuilder<DeliveryConfirmation> builder)
    {
        builder.HasKey(c => c.Id);

        builder.Property(c => c.ReceivedBy).HasMaxLength(200);
        builder.Property(c => c.DeliveryLocation).HasMaxLength(200);

        builder.HasIndex(c => c.ParcelId).IsUnique();
    }
}
