using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Infrastructure.Data.Configurations;

public class ParcelWatcherConfiguration : IEntityTypeConfiguration<ParcelWatcher>
{
    public void Configure(EntityTypeBuilder<ParcelWatcher> builder)
    {
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Email).IsRequired().HasMaxLength(254);
        builder.Property(w => w.Name).HasMaxLength(150);

        builder.HasIndex(w => w.Email);
    }
}
