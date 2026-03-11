using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Application.DTOs.TrackingEvents;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Services;

public class TrackingEventService(IApplicationDbContext db)
{
    public async Task<IReadOnlyList<TrackingEventDto>> GetByParcelIdAsync(
        Guid parcelId, TrackingEventQueryParams query, CancellationToken ct = default)
    {
        var q = db.TrackingEvents
            .Where(e => e.ParcelId == parcelId)
            .AsQueryable();

        if (query.From.HasValue)
            q = q.Where(e => e.Timestamp >= query.From.Value);

        if (query.To.HasValue)
            q = q.Where(e => e.Timestamp <= query.To.Value);

        q = query.SortDir?.ToLower() == "asc"
            ? q.OrderBy(e => e.Timestamp)
            : q.OrderByDescending(e => e.Timestamp);

        return await q.Select(e => MapToDto(e)).ToListAsync(ct);
    }

    public async Task<TrackingEventDto> AddEventAsync(
        Guid parcelId, CreateTrackingEventRequest request, CancellationToken ct = default)
    {
        var latestEvent = await db.TrackingEvents
            .Where(e => e.ParcelId == parcelId)
            .OrderByDescending(e => e.Timestamp)
            .FirstOrDefaultAsync(ct);

        if (latestEvent is not null && request.Timestamp < latestEvent.Timestamp)
            throw new ArgumentException($"Event timestamp must not be earlier than the latest event ({latestEvent.Timestamp:O}).");

        var ev = new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            EventType = request.EventType,
            Timestamp = request.Timestamp,
            Description = request.Description,
            LocationCity = request.LocationCity,
            LocationState = request.LocationState,
            LocationCountry = request.LocationCountry,
            DelayReason = request.DelayReason
        };

        db.TrackingEvents.Add(ev);

        // Sync parcel status when event is added
        var parcel = await db.Parcels.FindAsync([parcelId], ct);
        if (parcel is not null)
        {
            var mappedStatus = MapEventTypeToStatus(request.EventType);
            if (mappedStatus.HasValue)
            {
                parcel.Status = mappedStatus.Value;
                parcel.UpdatedAt = DateTime.UtcNow;
            }
        }

        await db.SaveChangesAsync(ct);
        return MapToDto(ev);
    }

    private static ParcelStatus? MapEventTypeToStatus(EventType eventType) => eventType switch
    {
        EventType.LabelCreated => ParcelStatus.LabelCreated,
        EventType.PickedUp => ParcelStatus.PickedUp,
        EventType.InTransit or EventType.ArrivedAtFacility or EventType.DepartedFacility
            or EventType.CustomsClearance or EventType.AddressCorrection => ParcelStatus.InTransit,
        EventType.OutForDelivery => ParcelStatus.OutForDelivery,
        EventType.Delivered => ParcelStatus.Delivered,
        EventType.DeliveryAttempted or EventType.Exception or EventType.HeldAtFacility => ParcelStatus.Exception,
        EventType.Returned => ParcelStatus.Returned,
        _ => null
    };

    private static TrackingEventDto MapToDto(TrackingEvent e) => new()
    {
        Id = e.Id,
        ParcelId = e.ParcelId,
        Timestamp = e.Timestamp,
        EventType = e.EventType.ToString(),
        Description = e.Description,
        LocationCity = e.LocationCity,
        LocationState = e.LocationState,
        LocationCountry = e.LocationCountry,
        DelayReason = e.DelayReason
    };
}
