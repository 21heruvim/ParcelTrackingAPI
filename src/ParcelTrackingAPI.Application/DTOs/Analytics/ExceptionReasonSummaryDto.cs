namespace ParcelTrackingAPI.Application.DTOs.Analytics;

public class ExceptionReasonSummaryDto
{
    public string Reason { get; init; } = string.Empty;
    public int Count { get; init; }
}
