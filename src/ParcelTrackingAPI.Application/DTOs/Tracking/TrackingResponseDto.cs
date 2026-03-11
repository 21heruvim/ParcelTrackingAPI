namespace ParcelTrackingAPI.Application.DTOs.Tracking;

public class TrackingResponseDto
{
    public string TrackingNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? RecipientCity { get; init; }
    public string? RecipientState { get; init; }
    public DateTime? ShippedAt { get; init; }
    public DateTime? DeliveredAt { get; init; }
    public int DaysInTransit { get; init; }
    public bool IsDelivered { get; init; }
}
