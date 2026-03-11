using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class TrackingEventConfiguration : IEntityTypeConfiguration<TrackingEvent>
{
    public void Configure(EntityTypeBuilder<TrackingEvent> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EventType).IsRequired();
        builder.Property(e => e.Description).IsRequired().HasMaxLength(500);
        builder.Property(e => e.LocationCity).HasMaxLength(100);
        builder.Property(e => e.LocationState).HasMaxLength(100);
        builder.Property(e => e.LocationCountry).HasMaxLength(100);
        builder.Property(e => e.DelayReason).HasMaxLength(500);

        builder.HasIndex(e => e.ParcelId);
        builder.HasIndex(e => e.Timestamp);
        builder.HasIndex(e => e.EventType);
    }
}
