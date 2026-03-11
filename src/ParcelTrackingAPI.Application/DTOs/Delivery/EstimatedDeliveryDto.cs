namespace ParcelTrackingAPI.Application.DTOs.Delivery;

public class EstimatedDeliveryDto
{
    public Guid ParcelId { get; init; }
    public DateOnly EarliestDelivery { get; init; }
    public DateOnly LatestDelivery { get; init; }
    public string Confidence { get; init; } = string.Empty;
    public string ServiceType { get; init; } = string.Empty;
    public bool IsInternational { get; init; }
}
