namespace ParcelTrackingAPI.Application.DTOs.TrackingEvents;

public class TrackingEventDto
{
    public Guid Id { get; init; }
    public Guid ParcelId { get; init; }
    public DateTime Timestamp { get; init; }
    public string EventType { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string? LocationCity { get; init; }
    public string? LocationState { get; init; }
    public string? LocationCountry { get; init; }
    public string? DelayReason { get; init; }
}
