namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class ParcelContentItemDto
{
    public Guid Id { get; init; }
    public Guid ParcelId { get; init; }
    public string HsCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitValue { get; init; }
    public string Currency { get; init; } = "USD";
    public decimal Weight { get; init; }
    public string WeightUnit { get; init; } = string.Empty;
    public string CountryOfOrigin { get; init; } = string.Empty;
}
