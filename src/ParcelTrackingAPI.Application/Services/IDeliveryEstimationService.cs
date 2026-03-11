using ParcelTrackingAPI.Application.DTOs.Delivery;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Application.Services;

public interface IDeliveryEstimationService
{
    EstimatedDeliveryDto Calculate(Parcel parcel, Address shipper, Address recipient);
    EstimatedDeliveryDto Recalculate(Parcel parcel, DateOnly fromDate);
}
