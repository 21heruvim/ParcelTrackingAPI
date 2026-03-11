namespace ParcelTrackingAPI.Application.DTOs.Analytics;

public class DailyAnalyticsDto
{
    public DateOnly Date { get; init; }
    public int Registered { get; init; }
    public int Delivered { get; init; }
    public int Exceptions { get; init; }
    public int ReturnedToSender { get; init; }
}
