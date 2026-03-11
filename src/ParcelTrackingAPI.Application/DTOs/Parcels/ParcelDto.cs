using ParcelTrackingAPI.Application.DTOs.Addresses;

namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class ParcelDto
{
    public Guid Id { get; init; }
    public string TrackingNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string ServiceType { get; init; } = string.Empty;
    public decimal Weight { get; init; }
    public string WeightUnit { get; init; } = string.Empty;
    public decimal Length { get; init; }
    public decimal Width { get; init; }
    public decimal Height { get; init; }
    public string DimensionUnit { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal? DeclaredValue { get; init; }
    public string Currency { get; init; } = "USD";
    public int DeliveryAttempts { get; init; }
    public DateTime? EstimatedDeliveryDate { get; init; }
    public int? DaysInTransit { get; init; }
    public bool IsDelivered { get; init; }
    public AddressDto ShipperAddress { get; init; } = null!;
    public AddressDto RecipientAddress { get; init; } = null!;
    public List<ParcelContentItemDto> ContentItems { get; init; } = [];
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
