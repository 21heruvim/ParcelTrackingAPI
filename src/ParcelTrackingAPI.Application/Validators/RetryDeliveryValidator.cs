using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.Delivery;

namespace ParcelTrackingAPI.Application.Validators;

public class RetryDeliveryValidator : AbstractValidator<RetryDeliveryRequest>
{
    public RetryDeliveryValidator()
    {
        RuleFor(x => x.NewEstimatedDeliveryDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("NewEstimatedDeliveryDate must be in the future.");
    }
}
