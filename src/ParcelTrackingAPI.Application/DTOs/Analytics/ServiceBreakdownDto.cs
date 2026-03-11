namespace ParcelTrackingAPI.Application.DTOs.Analytics;

public class ServiceBreakdownDto
{
    public string ServiceType { get; init; } = string.Empty;
    public int TotalParcels { get; init; }
    public double AvgDeliveryDays { get; init; }
}
