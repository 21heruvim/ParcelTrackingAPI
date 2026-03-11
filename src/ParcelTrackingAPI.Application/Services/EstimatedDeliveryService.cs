using ParcelTrackingAPI.Application.DTOs.Delivery;
using ParcelTrackingAPI.Application.StateMachine;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Services;

public class EstimatedDeliveryService : IDeliveryEstimationService
{
    // Min and max transit days per service type
    private static readonly Dictionary<ServiceType, (int Min, int Max)> TransitDays = new()
    {
        [ServiceType.Economy] = (5, 7),
        [ServiceType.Standard] = (3, 5),
        [ServiceType.Express] = (1, 2),
        [ServiceType.Overnight] = (1, 1)
    };

    public EstimatedDeliveryDto Calculate(Parcel parcel, Address shipper, Address recipient)
    {
        var international = !shipper.CountryCode.Equals(recipient.CountryCode, StringComparison.OrdinalIgnoreCase);
        return BuildDto(parcel, DateOnly.FromDateTime(DateTime.UtcNow), international);
    }

    public EstimatedDeliveryDto Recalculate(Parcel parcel, DateOnly fromDate)
    {
        // We don't have address here, default to domestic
        return BuildDto(parcel, fromDate, false);
    }

    private static EstimatedDeliveryDto BuildDto(Parcel parcel, DateOnly fromDate, bool international)
    {
        var (minDays, maxDays) = TransitDays[parcel.ServiceType];

        if (international)
        {
            minDays += 3;
            maxDays += 5;
        }

        var earliest = AddBusinessDays(fromDate, minDays);
        var latest = AddBusinessDays(fromDate, maxDays);

        var confidence = parcel.Status switch
        {
            ParcelStatus.OutForDelivery or ParcelStatus.Delivered => "High",
            ParcelStatus.InTransit => "Medium",
            _ => "Low"
        };

        return new EstimatedDeliveryDto
        {
            ParcelId = parcel.Id,
            EarliestDelivery = earliest,
            LatestDelivery = latest,
            Confidence = confidence,
            ServiceType = parcel.ServiceType.ToString(),
            IsInternational = international
        };
    }

    private static DateOnly AddBusinessDays(DateOnly start, int businessDays)
    {
        var date = start;
        var added = 0;
        while (added < businessDays)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday)
                added++;
        }
        return date;
    }
}
