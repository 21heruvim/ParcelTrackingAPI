using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Domain.Entities;

public class Parcel
{
    public Guid Id { get; set; }
    public string TrackingNumber { get; set; } = string.Empty;
    public ParcelStatus Status { get; set; }
    public ServiceType ServiceType { get; set; }

    public decimal Weight { get; set; }
    public WeightUnit WeightUnit { get; set; }
    public decimal Length { get; set; }
    public decimal Width { get; set; }
    public decimal Height { get; set; }
    public DimensionUnit DimensionUnit { get; set; }

    public Guid ShipperAddressId { get; set; }
    public Address ShipperAddress { get; set; } = null!;

    public Guid RecipientAddressId { get; set; }
    public Address RecipientAddress { get; set; } = null!;

    public string? Description { get; set; }
    public decimal? DeclaredValue { get; set; }
    public string Currency { get; set; } = "USD";

    public int DeliveryAttempts { get; set; }
    public DateTime? EstimatedDeliveryDate { get; set; }
    public DateTime? ActualDeliveryDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<TrackingEvent> TrackingEvents { get; set; } = [];
    public DeliveryConfirmation? DeliveryConfirmation { get; set; }
    public ICollection<ParcelContentItem> ContentItems { get; set; } = [];
    public ICollection<ParcelWatcher> Watchers { get; set; } = [];
}
