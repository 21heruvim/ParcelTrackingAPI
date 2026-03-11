using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.TrackingEvents;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Validators;

public class CreateTrackingEventValidator : AbstractValidator<CreateTrackingEventRequest>
{
    public CreateTrackingEventValidator()
    {
        RuleFor(x => x.EventType)
            .IsInEnum()
            .WithMessage($"EventType must be one of: {string.Join(", ", Enum.GetNames<EventType>())}.");
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.LocationCity).MaximumLength(100);
        RuleFor(x => x.LocationState).MaximumLength(100);
        RuleFor(x => x.LocationCountry).MaximumLength(100);
        RuleFor(x => x.DelayReason).MaximumLength(500);
    }
}
