namespace ParcelTrackingAPI.Application.DTOs.Analytics;

public class PerformanceAnalyticsDto
{
    public double DeliverySuccessRate { get; init; }
    public double FirstAttemptSuccessRate { get; init; }
    public double AverageAttemptsPerDelivery { get; init; }
    public double AverageExceptionsPerParcel { get; init; }
    public Dictionary<string, int> ExceptionsByType { get; init; } = [];
    public Dictionary<string, double> AverageDeliveryTimeByService { get; init; } = [];
}
