using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParcelTrackingAPI.Application.DTOs.Addresses;
using ParcelTrackingAPI.Application.DTOs.Common;
using ParcelTrackingAPI.Application.Services;

namespace ParcelTrackingAPI.API.Controllers;

/// <summary>Address management</summary>
/// <remarks>
/// Addresses are used as sender and recipient locations for parcels.
/// Each address is referenced by its ID when registering a parcel.
/// </remarks>
[ApiController]
[Route("api/v1/[controller]")]
[EnableRateLimiting("fixed")]
[Authorize]
public class AddressesController(
    IAddressService addressService,
    IValidator<CreateAddressRequest> createValidator,
    IValidator<UpdateAddressRequest> updateValidator,
    ILogger<AddressesController> logger) : ControllerBase
{
    /// <summary>Get all addresses</summary>
    /// <remarks>Returns a paginated list of addresses. Use these IDs when registering a parcel as sender or recipient.</remarks>
    /// <param name="page">Page number (default: 1)</param>
    /// <param name="pageSize">Items per page (default: 50)</param>
    /// <response code="200">Paginated list of addresses</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AddressDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await addressService.GetAllAsync(page, pageSize, ct);
        return Ok(result);
    }

    /// <summary>Get address by ID</summary>
    /// <param name="id">Address GUID</param>
    /// <response code="200">Address found</response>
    /// <response code="404">Address not found</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var address = await addressService.GetByIdAsync(id, ct);
        return address is null ? NotFound(ProblemDetails404("Address", id)) : Ok(address);
    }

    /// <summary>Create a new address</summary>
    /// <remarks>
    /// Required fields: Street1, City, State, PostalCode, CountryCode (ISO alpha-2), ContactName, Phone.
    /// </remarks>
    /// <response code="201">Address created, Location header points to the new resource</response>
    /// <response code="400">Validation failed</response>
    [HttpPost]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateAddressRequest request, CancellationToken ct)
    {
        var validation = await createValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var address = await addressService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = address.Id }, address);
    }

    /// <summary>Update an address</summary>
    /// <remarks>Full replacement (PUT semantics) — all fields must be provided.</remarks>
    /// <param name="id">Address GUID</param>
    /// <response code="200">Address updated</response>
    /// <response code="400">Validation failed</response>
    /// <response code="404">Address not found</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AddressDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddressRequest request, CancellationToken ct)
    {
        var validation = await updateValidator.ValidateAsync(request, ct);
        if (!validation.IsValid) return ValidationProblem(new ValidationProblemDetails(validation.ToDictionary()));

        var address = await addressService.UpdateAsync(id, request, ct);
        return address is null ? NotFound(ProblemDetails404("Address", id)) : Ok(address);
    }

    /// <summary>Delete an address</summary>
    /// <remarks>Returns 409 Conflict if the address is referenced by existing parcels.</remarks>
    /// <param name="id">Address GUID</param>
    /// <response code="204">Address deleted</response>
    /// <response code="404">Address not found</response>
    /// <response code="409">Address is referenced by one or more parcels</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try
        {
            var deleted = await addressService.DeleteAsync(id, ct);
            if (!deleted) return NotFound(ProblemDetails404("Address", id));
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning("Conflict deleting address {AddressId}: {Message}", id, ex.Message);
            return Conflict(new ProblemDetails
            {
                Type = "https://httpstatuses.com/409",
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = ex.Message
            });
        }
    }

    private static ProblemDetails ProblemDetails404(string entity, Guid id) => new()
    {
        Type = "https://httpstatuses.com/404",
        Title = "Not Found",
        Status = StatusCodes.Status404NotFound,
        Detail = $"{entity} with ID '{id}' was not found."
    };
}
