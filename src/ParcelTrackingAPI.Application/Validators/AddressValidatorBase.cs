using System.Text.RegularExpressions;
using FluentValidation;

namespace ParcelTrackingAPI.Application.Validators;

public abstract class AddressValidatorBase<T> : AbstractValidator<T>
    where T : IAddressFields
{
    private static readonly HashSet<string> SupportedCountryCodes = new(StringComparer.Ordinal)
    {
        "US", "CA", "MX", "GB", "DE", "FR", "ES", "IT", "NL", "BE",
        "AU", "NZ", "JP", "KR", "CN", "IN", "BR", "AR", "CL", "CO",
        "SE", "NO", "DK", "FI", "PL", "CZ", "AT", "CH", "IE", "PT"
    };

    private static readonly Dictionary<string, string> PostalCodePatterns = new()
    {
        ["US"] = @"^\d{5}(-\d{4})?$",
        ["CA"] = @"^[A-Z]\d[A-Z]\s?\d[A-Z]\d$",
        ["GB"] = @"^[A-Z]{1,2}\d[A-Z\d]?\s?\d[A-Z]{2}$",
        ["DE"] = @"^\d{5}$",
        ["FR"] = @"^\d{5}$",
        ["AU"] = @"^\d{4}$",
        ["JP"] = @"^\d{3}-?\d{4}$",
        ["BR"] = @"^\d{5}-?\d{3}$",
    };

    protected AddressValidatorBase()
    {
        RuleFor(x => x.Street1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Street2).MaximumLength(200).When(x => x.Street2 is not null);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CompanyName).MaximumLength(150).When(x => x.CompanyName is not null);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^[+]?[\d\s\-\(\)\.]{7,20}$")
            .WithMessage("Phone must be a valid phone number (7–20 digits, may include +, spaces, dashes, parentheses).");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email))
            .WithMessage("Email must be a valid email address.");

        RuleFor(x => x.CountryCode)
            .NotEmpty()
            .Length(2)
            .Matches(@"^[A-Z]{2}$").WithMessage("CountryCode must be a 2-letter uppercase ISO 3166-1 alpha-2 code (e.g. US, DE, GB).")
            .Must(code => SupportedCountryCodes.Contains(code))
            .WithMessage($"CountryCode is not supported. Supported codes: {string.Join(", ", SupportedCountryCodes.Order())}.");

        RuleFor(x => x.PostalCode)
            .NotEmpty()
            .MaximumLength(20)
            .Must((req, postalCode) => IsValidPostalCode(postalCode, req.CountryCode))
            .WithMessage("PostalCode format is invalid for the specified country.");
    }

    private static bool IsValidPostalCode(string postalCode, string countryCode)
    {
        if (!PostalCodePatterns.TryGetValue(countryCode, out var pattern))
            return postalCode.Length is >= 2 and <= 20;

        return Regex.IsMatch(postalCode, pattern);
    }
}
