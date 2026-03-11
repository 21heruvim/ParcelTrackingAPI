namespace ParcelTrackingAPI.Application.DTOs.TrackingEvents;

public class TrackingEventQueryParams
{
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public string? SortDir { get; init; } = "desc";
}
