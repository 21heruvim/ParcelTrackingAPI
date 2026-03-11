using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.Parcels;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Validators;

public class RegisterParcelValidator : AbstractValidator<RegisterParcelRequest>
{
    public RegisterParcelValidator()
    {
        RuleFor(x => x.ShipperAddressId).NotEmpty();
        RuleFor(x => x.RecipientAddressId).NotEmpty();
        RuleFor(x => x.ShipperAddressId).NotEqual(x => x.RecipientAddressId)
            .WithMessage("Shipper and recipient addresses must be different.");

        RuleFor(x => x.ServiceType)
            .NotEmpty()
            .Must(s => Enum.TryParse<ServiceType>(s, true, out _))
            .WithMessage($"ServiceType must be one of: {string.Join(", ", Enum.GetNames<ServiceType>())}.");

        RuleFor(x => x.WeightUnit)
            .NotEmpty()
            .Must(s => Enum.TryParse<WeightUnit>(s, true, out _))
            .WithMessage($"WeightUnit must be one of: {string.Join(", ", Enum.GetNames<WeightUnit>())}.");

        RuleFor(x => x.DimensionUnit)
            .NotEmpty()
            .Must(s => Enum.TryParse<DimensionUnit>(s, true, out _))
            .WithMessage($"DimensionUnit must be one of: {string.Join(", ", Enum.GetNames<DimensionUnit>())}.");

        RuleFor(x => x.Weight).GreaterThan(0).LessThanOrEqualTo(1000);
        RuleFor(x => x.Length).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.Width).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.Height).GreaterThan(0).LessThanOrEqualTo(500);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.DeclaredValue).GreaterThan(0).When(x => x.DeclaredValue.HasValue);

        RuleFor(x => x.ContentItems)
            .NotEmpty()
            .WithMessage("At least one content item is required.");

        RuleForEach(x => x.ContentItems).SetValidator(new RegisterParcelContentItemValidator());
    }
}

public class RegisterParcelContentItemValidator : AbstractValidator<RegisterParcelContentItemRequest>
{
    public RegisterParcelContentItemValidator()
    {
        RuleFor(x => x.HsCode)
            .NotEmpty()
            .Matches(@"^\d{4}\.\d{2}$")
            .WithMessage("HsCode must be in the format XXXX.XX (e.g. 8471.30).");

        RuleFor(x => x.Description).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CountryOfOrigin).NotEmpty().Length(2)
            .WithMessage("CountryOfOrigin must be a 2-letter ISO 3166-1 alpha-2 code.");
        RuleFor(x => x.Weight).GreaterThan(0);
        RuleFor(x => x.WeightUnit)
            .Must(s => Enum.TryParse<WeightUnit>(s, true, out _))
            .WithMessage($"WeightUnit must be one of: {string.Join(", ", Enum.GetNames<WeightUnit>())}.");
    }
}
