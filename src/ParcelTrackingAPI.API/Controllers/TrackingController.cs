using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParcelTrackingAPI.Application.DTOs.Tracking;
using ParcelTrackingAPI.Application.Services;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.API.Controllers;

/// <summary>Public parcel tracking — no API key required</summary>
[ApiController]
[Route("api/tracking")]
[EnableRateLimiting("fixed")]
[AllowAnonymous]
public class TrackingController(ParcelService parcelService, TrackingEventService trackingEventService) : ControllerBase
{
    /// <summary>Track a parcel by tracking number (public)</summary>
    /// <param name="trackingNumber">Tracking number (e.g. PKT7G4KM2XB9NQ1)</param>
    /// <response code="200">Parcel tracking info</response>
    /// <response code="404">No parcel with that tracking number</response>
    [HttpGet("{trackingNumber}")]
    [ProducesResponseType(typeof(TrackingResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Track(string trackingNumber, CancellationToken ct)
    {
        var parcel = await parcelService.GetEntityByTrackingNumberAsync(trackingNumber, ct);
        if (parcel is null)
        {
            return NotFound(new ProblemDetails
            {
                Type = "https://httpstatuses.com/404",
                Title = "Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"No parcel found with tracking number '{trackingNumber}'."
            });
        }

        var events = await trackingEventService.GetByParcelIdAsync(
            parcel.Id, new Application.DTOs.TrackingEvents.TrackingEventQueryParams { SortDir = "asc" }, ct);

        var shippedAt = events.FirstOrDefault(e => e.EventType != nameof(EventType.LabelCreated))?.Timestamp;
        var deliveredAt = parcel.ActualDeliveryDate;

        var daysInTransit = shippedAt.HasValue
            ? deliveredAt.HasValue
                ? (int)(deliveredAt.Value - shippedAt.Value).TotalDays
                : (int)(DateTime.UtcNow - shippedAt.Value).TotalDays
            : 0;

        var response = new TrackingResponseDto
        {
            TrackingNumber = parcel.TrackingNumber,
            Status = parcel.Status.ToString(),
            RecipientCity = parcel.RecipientAddress?.City,
            RecipientState = parcel.RecipientAddress?.State,
            ShippedAt = shippedAt,
            DeliveredAt = deliveredAt,
            DaysInTransit = daysInTransit,
            IsDelivered = parcel.Status == ParcelStatus.Delivered
        };

        return Ok(response);
    }
}
