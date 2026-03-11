using Microsoft.EntityFrameworkCore;
using ParcelTrackingAPI.Application.DTOs.Delivery;
using ParcelTrackingAPI.Application.DTOs.Parcels;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Application.StateMachine;
using ParcelTrackingAPI.Domain.Entities;
using ParcelTrackingAPI.Domain.Enums;
using ParcelTrackingAPI.Domain.Exceptions;

namespace ParcelTrackingAPI.Application.Services;

public class DeliveryService(IApplicationDbContext db, IDeliveryEstimationService eddService)
{
    private const int MaxDeliveryAttempts = 3;

    public async Task<DeliveryConfirmationDto?> ConfirmDeliveryAsync(
        Guid parcelId, ConfirmDeliveryRequest request, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .FirstOrDefaultAsync(p => p.Id == parcelId, ct);

        if (parcel is null) return null;

        var existingConfirmation = await db.DeliveryConfirmations
            .FirstOrDefaultAsync(c => c.ParcelId == parcelId, ct);
        if (existingConfirmation is not null)
            throw new InvalidOperationException("Delivery confirmation already exists for this parcel.");

        ParcelStateMachine.ValidateTransition(parcel.Status, ParcelStatus.Delivered);

        parcel.Status = ParcelStatus.Delivered;
        parcel.ActualDeliveryDate = request.DeliveredAt;
        parcel.UpdatedAt = DateTime.UtcNow;

        var confirmation = new DeliveryConfirmation
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            ReceivedBy = request.ReceivedBy,
            SignatureImage = request.SignatureImage,
            DeliveryLocation = request.DeliveryLocation,
            DeliveredAt = request.DeliveredAt,
            CreatedAt = DateTime.UtcNow
        };

        db.DeliveryConfirmations.Add(confirmation);

        db.TrackingEvents.Add(new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            EventType = EventType.Delivered,
            Timestamp = request.DeliveredAt,
            Description = $"Parcel delivered and received by {request.ReceivedBy}.",
            LocationCity = parcel.RecipientAddress.City
        });

        await db.SaveChangesAsync(ct);

        return MapConfirmationToDto(confirmation, parcel.TrackingNumber,
            parcel.EstimatedDeliveryDate.HasValue
                ? request.DeliveredAt <= parcel.EstimatedDeliveryDate.Value
                : null);
    }

    public async Task<DeliveryConfirmationDto?> GetProofOfDeliveryAsync(Guid parcelId, CancellationToken ct = default)
    {
        var confirmation = await db.DeliveryConfirmations
            .Include(c => c.Parcel)
            .FirstOrDefaultAsync(c => c.ParcelId == parcelId, ct);

        if (confirmation is null) return null;

        bool? isOnTime = confirmation.Parcel.ActualDeliveryDate.HasValue && confirmation.Parcel.EstimatedDeliveryDate.HasValue
            ? confirmation.Parcel.ActualDeliveryDate.Value <= confirmation.Parcel.EstimatedDeliveryDate.Value
            : null;

        return MapConfirmationToDto(confirmation, confirmation.Parcel.TrackingNumber, isOnTime);
    }

    public async Task<ParcelDto?> ReportExceptionAsync(
        Guid parcelId, ReportExceptionRequest request, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .FirstOrDefaultAsync(p => p.Id == parcelId, ct);

        if (parcel is null) return null;

        ParcelStateMachine.ValidateTransition(parcel.Status, ParcelStatus.Exception);

        parcel.Status = ParcelStatus.Exception;
        parcel.DeliveryAttempts++;
        parcel.UpdatedAt = DateTime.UtcNow;

        db.TrackingEvents.Add(new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            EventType = EventType.Exception,
            Timestamp = DateTime.UtcNow,
            Description = $"Exception: {request.Reason}{(string.IsNullOrEmpty(request.Description) ? string.Empty : " — " + request.Description)}",
            LocationCity = parcel.RecipientAddress.City
        });

        await db.SaveChangesAsync(ct);

        return ParcelService.MapToDto(parcel);
    }

    public async Task<ParcelDto?> RetryDeliveryAsync(
        Guid parcelId, RetryDeliveryRequest request, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .Include(p => p.ContentItems)
            .FirstOrDefaultAsync(p => p.Id == parcelId, ct);

        if (parcel is null) return null;

        if (parcel.Status != ParcelStatus.Exception)
            throw new InvalidStatusTransitionException(parcel.Status, ParcelStatus.InTransit);

        if (parcel.DeliveryAttempts >= MaxDeliveryAttempts)
        {
            ParcelStateMachine.ValidateTransition(parcel.Status, ParcelStatus.Returned);
            parcel.Status = ParcelStatus.Returned;
            parcel.UpdatedAt = DateTime.UtcNow;

            db.TrackingEvents.Add(new TrackingEvent
            {
                Id = Guid.NewGuid(),
                ParcelId = parcelId,
                EventType = EventType.Returned,
                Timestamp = DateTime.UtcNow,
                Description = $"Maximum delivery attempts ({MaxDeliveryAttempts}) reached. Returning to sender.",
                LocationCity = parcel.ShipperAddress.City
            });

            await db.SaveChangesAsync(ct);
            return ParcelService.MapToDto(parcel);
        }

        ParcelStateMachine.ValidateTransition(parcel.Status, ParcelStatus.InTransit);
        parcel.Status = ParcelStatus.InTransit;
        parcel.EstimatedDeliveryDate = request.NewEstimatedDeliveryDate;
        parcel.UpdatedAt = DateTime.UtcNow;

        db.TrackingEvents.Add(new TrackingEvent
        {
            Id = Guid.NewGuid(),
            ParcelId = parcelId,
            EventType = EventType.InTransit,
            Timestamp = DateTime.UtcNow,
            Description = $"Retry delivery scheduled. New estimated delivery: {request.NewEstimatedDeliveryDate:yyyy-MM-dd}.",
            LocationCity = parcel.ShipperAddress.City
        });

        await db.SaveChangesAsync(ct);

        return ParcelService.MapToDto(parcel);
    }

    public async Task<EstimatedDeliveryDto?> GetEstimatedDeliveryAsync(Guid parcelId, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .FirstOrDefaultAsync(p => p.Id == parcelId, ct);

        if (parcel is null) return null;

        return eddService.Calculate(parcel, parcel.ShipperAddress, parcel.RecipientAddress);
    }

    public async Task<EstimatedDeliveryDto?> RecalculateEstimatedDeliveryAsync(Guid parcelId, CancellationToken ct = default)
    {
        var parcel = await db.Parcels
            .Include(p => p.ShipperAddress)
            .Include(p => p.RecipientAddress)
            .FirstOrDefaultAsync(p => p.Id == parcelId, ct);

        if (parcel is null) return null;

        var result = eddService.Calculate(parcel, parcel.ShipperAddress, parcel.RecipientAddress);
        parcel.EstimatedDeliveryDate = result.LatestDelivery.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        parcel.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        return result;
    }

    private static DeliveryConfirmationDto MapConfirmationToDto(
        DeliveryConfirmation c, string trackingNumber, bool? isOnTime) => new()
    {
        Id = c.Id,
        ParcelId = c.ParcelId,
        TrackingNumber = trackingNumber,
        ReceivedBy = c.ReceivedBy,
        DeliveryLocation = c.DeliveryLocation,
        HasSignature = !string.IsNullOrEmpty(c.SignatureImage),
        SignatureImage = c.SignatureImage,
        DeliveredAt = c.DeliveredAt,
        CreatedAt = c.CreatedAt,
        IsOnTime = isOnTime
    };
}
