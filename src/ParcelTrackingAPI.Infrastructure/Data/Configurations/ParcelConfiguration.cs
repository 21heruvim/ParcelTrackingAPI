using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class ParcelConfiguration : IEntityTypeConfiguration<Parcel>
{
    public void Configure(EntityTypeBuilder<Parcel> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TrackingNumber).IsRequired().HasMaxLength(50);
        builder.HasIndex(p => p.TrackingNumber).IsUnique();

        builder.Property(p => p.Status).IsRequired();
        builder.Property(p => p.ServiceType).IsRequired();

        builder.Property(p => p.Weight).HasPrecision(10, 2);
        builder.Property(p => p.Length).HasPrecision(10, 2);
        builder.Property(p => p.Width).HasPrecision(10, 2);
        builder.Property(p => p.Height).HasPrecision(10, 2);
        builder.Property(p => p.DeclaredValue).HasPrecision(12, 2);
        builder.Property(p => p.Currency).HasMaxLength(3);

        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.ActualDeliveryDate).IsRequired(false);

        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.CreatedAt);

        builder.HasMany(p => p.TrackingEvents)
            .WithOne(e => e.Parcel)
            .HasForeignKey(e => e.ParcelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.DeliveryConfirmation)
            .WithOne(c => c.Parcel)
            .HasForeignKey<DeliveryConfirmation>(c => c.ParcelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.ContentItems)
            .WithOne(c => c.Parcel)
            .HasForeignKey(c => c.ParcelId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Watchers)
            .WithMany(w => w.Parcels);
    }
}
