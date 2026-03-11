using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.DTOs.TrackingEvents;

public class CreateTrackingEventRequest
{
    public DateTime Timestamp { get; init; }
    public EventType EventType { get; init; }
    public string Description { get; init; } = string.Empty;
    public string? LocationCity { get; init; }
    public string? LocationState { get; init; }
    public string? LocationCountry { get; init; }
    public string? DelayReason { get; init; }
}
