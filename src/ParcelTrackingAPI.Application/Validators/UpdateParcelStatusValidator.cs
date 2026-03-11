using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.Parcels;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Validators;

public class UpdateParcelStatusValidator : AbstractValidator<UpdateParcelStatusRequest>
{
    public UpdateParcelStatusValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => Enum.TryParse<ParcelStatus>(s, true, out _))
            .WithMessage($"Status must be one of: {string.Join(", ", Enum.GetNames<ParcelStatus>())}.");
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}
