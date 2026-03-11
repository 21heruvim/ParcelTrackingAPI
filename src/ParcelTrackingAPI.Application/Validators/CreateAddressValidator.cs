using ParcelTrackingAPI.Application.DTOs.Addresses;

namespace ParcelTrackingAPI.Application.Validators;

public class CreateAddressValidator : AddressValidatorBase<CreateAddressRequest>
{
    public CreateAddressValidator() : base() { }
}
