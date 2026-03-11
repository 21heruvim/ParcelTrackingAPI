namespace ParcelTrackingAPI.Application.DTOs.Delivery;

public class ConfirmDeliveryRequest
{
    public string ReceivedBy { get; init; } = string.Empty;
    public string DeliveryLocation { get; init; } = string.Empty;
    public string? SignatureImage { get; init; }
    public DateTime DeliveredAt { get; init; }
}
