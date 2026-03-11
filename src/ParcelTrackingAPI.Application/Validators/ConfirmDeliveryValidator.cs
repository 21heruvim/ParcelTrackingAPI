using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.Delivery;

namespace ParcelTrackingAPI.Application.Validators;

public class ConfirmDeliveryValidator : AbstractValidator<ConfirmDeliveryRequest>
{
    public ConfirmDeliveryValidator()
    {
        RuleFor(x => x.ReceivedBy).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryLocation).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveredAt)
            .LessThanOrEqualTo(DateTime.UtcNow.AddMinutes(5))
            .WithMessage("DeliveredAt must not be in the future.");
    }
}
