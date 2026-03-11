namespace ParcelTrackingAPI.Domain.Entities;

public class ParcelWatcher
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Name { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<Parcel> Parcels { get; set; } = [];
}
