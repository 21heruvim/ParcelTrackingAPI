namespace ParcelTrackingAPI.Application.DTOs.Delivery;

public class DeliveryConfirmationDto
{
    public Guid Id { get; init; }
    public Guid ParcelId { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
    public string? ReceivedBy { get; init; }
    public string? DeliveryLocation { get; init; }
    public bool HasSignature { get; init; }
    public string? SignatureImage { get; init; }
    public DateTime DeliveredAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public bool? IsOnTime { get; init; }
}
