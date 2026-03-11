using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Domain.Entities;

public class TrackingEvent
{
    public Guid Id { get; set; }
    public Guid ParcelId { get; set; }
    public Parcel Parcel { get; set; } = null!;

    public EventType EventType { get; set; }
    public DateTime Timestamp { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? LocationCity { get; set; }
    public string? LocationState { get; set; }
    public string? LocationCountry { get; set; }
    public string? DelayReason { get; set; }
}
