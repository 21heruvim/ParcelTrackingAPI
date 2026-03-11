namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class RegisterParcelRequest
{
    public Guid ShipperAddressId { get; init; }
    public Guid RecipientAddressId { get; init; }
    public string ServiceType { get; init; } = string.Empty;
    public decimal Weight { get; init; }
    public string WeightUnit { get; init; } = "Kg";
    public decimal Length { get; init; }
    public decimal Width { get; init; }
    public decimal Height { get; init; }
    public string DimensionUnit { get; init; } = "Cm";
    public string? Description { get; init; }
    public decimal? DeclaredValue { get; init; }
    public string? Currency { get; init; } = "USD";
    public List<RegisterParcelContentItemRequest> ContentItems { get; init; } = [];
}
