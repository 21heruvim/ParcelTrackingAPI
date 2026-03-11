using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.DTOs.Delivery;

public class ReportExceptionRequest
{
    public ExceptionReason Reason { get; init; }
    public string? Description { get; init; }
}
