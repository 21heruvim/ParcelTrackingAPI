namespace ParcelTrackingAPI.Application.DTOs.Analytics;

public class AnalyticsSummaryDto
{
    public int TotalParcels { get; init; }
    public int Delivered { get; init; }
    public int InTransit { get; init; }
    public int Exceptions { get; init; }
    public double AverageDeliveryTimeHours { get; init; }
    public double OnTimePercentage { get; init; }
}
