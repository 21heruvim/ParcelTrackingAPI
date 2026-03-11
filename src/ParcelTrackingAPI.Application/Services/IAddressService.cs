using ParcelTrackingAPI.Application.DTOs.Addresses;
using ParcelTrackingAPI.Application.DTOs.Common;

namespace ParcelTrackingAPI.Application.Services;

public interface IAddressService
{
    Task<PagedResult<AddressDto>> GetAllAsync(int page = 1, int pageSize = 50, CancellationToken ct = default);
    Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AddressDto> CreateAsync(CreateAddressRequest request, CancellationToken ct = default);
    Task<AddressDto?> UpdateAsync(Guid id, UpdateAddressRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}
