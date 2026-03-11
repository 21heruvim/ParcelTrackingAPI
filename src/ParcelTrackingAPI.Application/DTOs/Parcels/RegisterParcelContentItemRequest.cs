namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class RegisterParcelContentItemRequest
{
    public string HsCode { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitValue { get; init; }
    public string Currency { get; init; } = "USD";
    public decimal Weight { get; init; }
    public string WeightUnit { get; init; } = "Kg";
    public string CountryOfOrigin { get; init; } = string.Empty;
}
