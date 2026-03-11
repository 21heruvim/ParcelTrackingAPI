using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Domain.Entities;

public class ParcelContentItem
{
    public Guid Id { get; set; }
    public Guid ParcelId { get; set; }
    public Parcel Parcel { get; set; } = null!;
    public string HsCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitValue { get; set; }
    public string Currency { get; set; } = "USD";
    public decimal Weight { get; set; }
    public WeightUnit WeightUnit { get; set; }
    public string CountryOfOrigin { get; set; } = string.Empty;
}
