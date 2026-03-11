using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.DTOs.Parcels;

public class ParcelQueryParams
{
    public string? Status { get; init; }
    public ServiceType? ServiceType { get; init; }
    public Guid? ShipperAddressId { get; init; }
    public Guid? RecipientAddressId { get; init; }
    public DateTime? CreatedFrom { get; init; }
    public DateTime? CreatedTo { get; init; }
    public string? Search { get; init; }
    public string? SortBy { get; init; } = "createdAt";
    public bool SortDescending { get; init; } = true;
    public string? Cursor { get; init; }
    public int PageSize { get; init; } = 20;
}
