using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.JsonPatch;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParcelTrackingAPI.Application.DTOs.Common;
using ParcelTrackingAPI.Application.DTOs.Delivery;
using ParcelTrackingAPI.Application.DTOs.Parcels;
using ParcelTrackingAPI.Application.DTOs.TrackingEvents;
using ParcelTrackingAPI.Application.Services;

namespace ParcelTrackingAPI.API.Controllers;

/// <summary>Parcel registration, retrieval, tracking, and lifecycle management</summary>
[ApiController]
[Route("api/v1/[controller]")]
[EnableRateLimiting("fixed")]
[Authorize]
public class ParcelsController(
    ParcelService parcelService,
    TrackingEventService trackingEventService,
    DeliveryService deliveryService,
    IAddressService addressService,
    IValidator<RegisterParcelRequest> registerValidator,
    IValidator<UpdateParcelStatusRequest> statusValidator,
    IValidator<ConfirmDeliveryRequest> confirmValidator,
    IValidator<ReportExceptionRequest> exceptionValidator,
    IValidator<RetryDeliveryRequest> retryValidator,
    IValidator<CreateTrackingEventRequest> eventValidator) : ControllerBase
{
    // ─── Parcel Registration & Retrieval ──────────────────────────────────────

    /// <summary>Register a new parcel</summary>
    [Tags("Parcels")]
    [HttpPost]
    [ProducesResponseType(typeof(ParcelDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] RegisterParcelRequest request, CancellationToken ct)
    {
        var validation = await registerValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        if (!await addressService.ExistsAsync(request.ShipperAddressId, ct))
            return NotFound(Problem404("Address", request.ShipperAddressId, "shipperAddressId"));

        if (!await addressService.ExistsAsync(request.RecipientAddressId, ct))
            return NotFound(Problem404("Address", request.RecipientAddressId, "recipientAddressId"));

        var parcel = await parcelService.RegisterAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = parcel.Id }, parcel);
    }

    /// <summary>Get all parcels with filtering, search, and cursor pagination</summary>
    [Tags("Parcels")]
    [HttpGet]
    [ResponseCache(Duration = 30, VaryByQueryKeys = ["*"])]
    [ProducesResponseType(typeof(PagedResult<ParcelDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ParcelQueryParams query, CancellationToken ct)
    {
        var result = await parcelService.GetAllAsync(query, ct);
        return Ok(result);
    }

    /// <summary>Get parcels with active exceptions</summary>
    /// <remarks>Must be registered BEFORE {id:guid} to avoid route conflict.</remarks>
    [Tags("Parcels")]
    [HttpGet("exceptions")]
    [ProducesResponseType(typeof(IReadOnlyList<ParcelDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExceptions(CancellationToken ct)
    {
        var parcels = await parcelService.GetExceptionsAsync(ct);
        return Ok(parcels);
    }

    /// <summary>Get parcel by ID</summary>
    [Tags("Parcels")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ParcelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var parcel = await parcelService.GetByIdAsync(id, ct);
        return parcel is null ? NotFound(Problem404("Parcel", id)) : Ok(parcel);
    }

    // ─── Status Lifecycle ─────────────────────────────────────────────────────

    /// <summary>Update parcel status (state machine validated)</summary>
    [Tags("Parcels")]
    [HttpPatch("{id:guid}")]
    [Consumes("application/json-patch+json")]
    [ProducesResponseType(typeof(ParcelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] JsonPatchDocument<UpdateParcelStatusRequest> patchDoc, CancellationToken ct)
    {
        if (patchDoc is null) return BadRequest();

        var patchRequest = new UpdateParcelStatusRequest();
        patchDoc.ApplyTo(patchRequest, ModelState);

        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var validation = await statusValidator.ValidateAsync(patchRequest, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var parcel = await parcelService.UpdateStatusAsync(id, patchRequest, ct);
        return parcel is null ? NotFound(Problem404("Parcel", id)) : Ok(parcel);
    }

    // ─── Tracking Events ──────────────────────────────────────────────────────

    /// <summary>Get tracking event history for a parcel</summary>
    [Tags("Tracking Events")]
    [HttpGet("{id:guid}/events")]
    [ProducesResponseType(typeof(IReadOnlyList<TrackingEventDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEvents(Guid id, [FromQuery] TrackingEventQueryParams query, CancellationToken ct)
    {
        var parcel = await parcelService.GetByIdAsync(id, ct);
        if (parcel is null) return NotFound(Problem404("Parcel", id));

        var events = await trackingEventService.GetByParcelIdAsync(id, query, ct);
        return Ok(events);
    }

    /// <summary>Add a manual tracking event to a parcel</summary>
    [Tags("Tracking Events")]
    [HttpPost("{id:guid}/events")]
    [ProducesResponseType(typeof(TrackingEventDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddEvent(Guid id, [FromBody] CreateTrackingEventRequest request, CancellationToken ct)
    {
        var validation = await eventValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var parcel = await parcelService.GetByIdAsync(id, ct);
        if (parcel is null) return NotFound(Problem404("Parcel", id));

        var ev = await trackingEventService.AddEventAsync(id, request, ct);
        return StatusCode(StatusCodes.Status201Created, ev);
    }

    // ─── Delivery Confirmation ────────────────────────────────────────────────

    /// <summary>Confirm delivery of a parcel (Proof of Delivery)</summary>
    [Tags("Delivery")]
    [HttpPost("{trackingNumber}/delivery-confirmation")]
    [ProducesResponseType(typeof(DeliveryConfirmationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ConfirmDelivery(string trackingNumber, [FromBody] ConfirmDeliveryRequest request, CancellationToken ct)
    {
        var validation = await confirmValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var parcel = await parcelService.GetEntityByTrackingNumberAsync(trackingNumber, ct);
        if (parcel is null) return NotFound(new ProblemDetails
        {
            Type = "https://httpstatuses.com/404",
            Title = "Not Found",
            Status = StatusCodes.Status404NotFound,
            Detail = $"No parcel found with tracking number '{trackingNumber}'."
        });

        DeliveryConfirmationDto? confirmation;
        try
        {
            confirmation = await deliveryService.ConfirmDeliveryAsync(parcel.Id, request, ct);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails
            {
                Type = "https://httpstatuses.com/409",
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = ex.Message
            });
        }

        return confirmation is null ? NotFound(Problem404("Parcel", parcel.Id)) : StatusCode(StatusCodes.Status201Created, confirmation);
    }

    /// <summary>Get proof of delivery for a parcel</summary>
    [Tags("Delivery")]
    [HttpGet("{trackingNumber}/delivery-confirmation")]
    [ProducesResponseType(typeof(DeliveryConfirmationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProofOfDelivery(string trackingNumber, CancellationToken ct)
    {
        var parcel = await parcelService.GetEntityByTrackingNumberAsync(trackingNumber, ct);
        if (parcel is null) return NotFound(new ProblemDetails
        {
            Type = "https://httpstatuses.com/404",
            Title = "Not Found",
            Status = StatusCodes.Status404NotFound,
            Detail = $"No parcel found with tracking number '{trackingNumber}'."
        });

        var pod = await deliveryService.GetProofOfDeliveryAsync(parcel.Id, ct);
        return pod is null
            ? NotFound(new ProblemDetails
            {
                Type = "https://httpstatuses.com/404",
                Title = "Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"No proof of delivery found for parcel '{trackingNumber}'."
            })
            : Ok(pod);
    }

    // ─── Exception Handling & Retry ───────────────────────────────────────────

    /// <summary>Report a delivery exception</summary>
    [Tags("Exceptions")]
    [HttpPost("{id:guid}/exception")]
    [ProducesResponseType(typeof(ParcelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ReportException(Guid id, [FromBody] ReportExceptionRequest request, CancellationToken ct)
    {
        var validation = await exceptionValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var parcel = await deliveryService.ReportExceptionAsync(id, request, ct);
        return parcel is null ? NotFound(Problem404("Parcel", id)) : Ok(parcel);
    }

    /// <summary>Schedule a retry delivery attempt</summary>
    [Tags("Exceptions")]
    [HttpPost("{id:guid}/retry")]
    [ProducesResponseType(typeof(ParcelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RetryDelivery(Guid id, [FromBody] RetryDeliveryRequest request, CancellationToken ct)
    {
        var validation = await retryValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var parcel = await deliveryService.RetryDeliveryAsync(id, request, ct);
        return parcel is null ? NotFound(Problem404("Parcel", id)) : Ok(parcel);
    }

    // ─── Estimated Delivery ───────────────────────────────────────────────────

    /// <summary>Get estimated delivery date for a parcel</summary>
    [Tags("Delivery")]
    [HttpGet("{id:guid}/delivery-estimate")]
    [ProducesResponseType(typeof(EstimatedDeliveryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEstimatedDelivery(Guid id, CancellationToken ct)
    {
        var edd = await deliveryService.GetEstimatedDeliveryAsync(id, ct);
        return edd is null ? NotFound(Problem404("Parcel", id)) : Ok(edd);
    }

    /// <summary>Recalculate estimated delivery date for a parcel</summary>
    [Tags("Delivery")]
    [HttpPut("{id:guid}/delivery-estimate/recalculate")]
    [ProducesResponseType(typeof(EstimatedDeliveryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecalculateEstimatedDelivery(Guid id, CancellationToken ct)
    {
        var edd = await deliveryService.RecalculateEstimatedDeliveryAsync(id, ct);
        return edd is null ? NotFound(Problem404("Parcel", id)) : Ok(edd);
    }

    private static ProblemDetails Problem404(string entity, Guid id, string? field = null) => new()
    {
        Type = "https://httpstatuses.com/404",
        Title = "Not Found",
        Status = StatusCodes.Status404NotFound,
        Detail = field is not null
            ? $"{entity} with ID '{id}' referenced in '{field}' was not found."
            : $"{entity} with ID '{id}' was not found."
    };
}
