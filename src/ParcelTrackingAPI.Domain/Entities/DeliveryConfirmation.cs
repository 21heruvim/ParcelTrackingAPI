namespace ParcelTrackingAPI.Domain.Entities;

public class DeliveryConfirmation
{
    public Guid Id { get; set; }
    public Guid ParcelId { get; set; }
    public Parcel Parcel { get; set; } = null!;

    public string? ReceivedBy { get; set; }
    public string? SignatureImage { get; set; }
    public string? DeliveryLocation { get; set; }
    public DateTime DeliveredAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
