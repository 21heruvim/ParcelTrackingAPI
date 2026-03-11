using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParcelTrackingAPI.Application.DTOs.Addresses;
using ParcelTrackingAPI.Application.DTOs.Common;
using ParcelTrackingAPI.Application.Interfaces;
using ParcelTrackingAPI.Domain.Entities;

namespace ParcelTrackingAPI.Application.Services;

public class AddressService(IApplicationDbContext db, ILogger<AddressService> logger) : IAddressService
{
    public async Task<PagedResult<AddressDto>> GetAllAsync(int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        var totalCount = await db.Addresses.CountAsync(ct);

        var addresses = await db.Addresses
            .OrderBy(a => a.City)
            .ThenBy(a => a.Street1)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => MapToDto(a))
            .ToListAsync(ct);

        return new PagedResult<AddressDto>
        {
            Items = addresses,
            TotalCount = totalCount,
            PageSize = pageSize
        };
    }

    public async Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var address = await db.Addresses.FindAsync([id], ct);
        return address is null ? null : MapToDto(address);
    }

    public async Task<AddressDto> CreateAsync(CreateAddressRequest request, CancellationToken ct = default)
    {
        var address = new Address
        {
            Id = Guid.NewGuid(),
            Street1 = request.Street1,
            Street2 = request.Street2,
            City = request.City,
            State = request.State,
            PostalCode = request.PostalCode,
            CountryCode = request.CountryCode,
            IsResidential = request.IsResidential,
            ContactName = request.ContactName,
            CompanyName = request.CompanyName,
            Phone = request.Phone,
            Email = request.Email,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Addresses.Add(address);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Created address {AddressId} for {ContactName} in {City}",
            address.Id, address.ContactName, address.City);

        return MapToDto(address);
    }

    public async Task<AddressDto?> UpdateAsync(Guid id, UpdateAddressRequest request, CancellationToken ct = default)
    {
        var address = await db.Addresses.FindAsync([id], ct);
        if (address is null) return null;

        address.Street1 = request.Street1;
        address.Street2 = request.Street2;
        address.City = request.City;
        address.State = request.State;
        address.PostalCode = request.PostalCode;
        address.CountryCode = request.CountryCode;
        address.IsResidential = request.IsResidential;
        address.ContactName = request.ContactName;
        address.CompanyName = request.CompanyName;
        address.Phone = request.Phone;
        address.Email = request.Email;
        address.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Updated address {AddressId}", address.Id);

        return MapToDto(address);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var address = await db.Addresses.FindAsync([id], ct);
        if (address is null) return false;

        var isReferenced = await db.Parcels
            .AnyAsync(p => p.ShipperAddressId == id || p.RecipientAddressId == id, ct);

        if (isReferenced)
            throw new InvalidOperationException(
                "Cannot delete address. It is referenced by existing parcels.");

        db.Addresses.Remove(address);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Deleted address {AddressId}", id);

        return true;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => await db.Addresses.AnyAsync(a => a.Id == id, ct);

    private static AddressDto MapToDto(Address a) => new()
    {
        Id = a.Id,
        Street1 = a.Street1,
        Street2 = a.Street2,
        City = a.City,
        State = a.State,
        PostalCode = a.PostalCode,
        CountryCode = a.CountryCode,
        IsResidential = a.IsResidential,
        ContactName = a.ContactName,
        CompanyName = a.CompanyName,
        Phone = a.Phone,
        Email = a.Email,
        CreatedAt = a.CreatedAt,
        UpdatedAt = a.UpdatedAt
    };
}
