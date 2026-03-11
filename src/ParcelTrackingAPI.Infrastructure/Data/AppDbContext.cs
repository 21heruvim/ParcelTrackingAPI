using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Infrastructure.Data.Configurations;

namespace ParcelTrackingAPI.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<TrackingEvent> TrackingEvents => Set<TrackingEvent>();
    public DbSet<DeliveryConfirmation> DeliveryConfirmations => Set<DeliveryConfirmation>();
    public DbSet<ParcelContentItem> ParcelContentItems => Set<ParcelContentItem>();
    public DbSet<ParcelWatcher> ParcelWatchers => Set<ParcelWatcher>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AddressConfiguration());
        modelBuilder.ApplyConfiguration(new ParcelConfiguration());
        modelBuilder.ApplyConfiguration(new TrackingEventConfiguration());
        modelBuilder.ApplyConfiguration(new DeliveryConfirmationConfiguration());
        modelBuilder.ApplyConfiguration(new ParcelContentItemConfiguration());
        modelBuilder.ApplyConfiguration(new ParcelWatcherConfiguration());
    }
}
