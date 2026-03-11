namespace ParcelTrackingAPI.Application.Validators;

public interface IAddressFields
{
    string Street1 { get; }
    string? Street2 { get; }
    string City { get; }
    string State { get; }
    string PostalCode { get; }
    string CountryCode { get; }
    string ContactName { get; }
    string? CompanyName { get; }
    string Phone { get; }
    string? Email { get; }
}
