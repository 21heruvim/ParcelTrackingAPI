using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Address> Addresses { get; }
    DbSet<Parcel> Parcels { get; }
    DbSet<TrackingEvent> TrackingEvents { get; }
    DbSet<DeliveryConfirmation> DeliveryConfirmations { get; }
    DbSet<ParcelContentItem> ParcelContentItems { get; }
    DbSet<ParcelWatcher> ParcelWatchers { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
