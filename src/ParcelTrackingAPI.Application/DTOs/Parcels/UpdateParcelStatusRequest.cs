namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class UpdateParcelStatusRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
