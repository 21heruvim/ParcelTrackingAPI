using FluentValidation;
using ParcelTrackingAPI.Application.DTOs.Delivery;
using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Application.Validators;

public class ReportExceptionValidator : AbstractValidator<ReportExceptionRequest>
{
    public ReportExceptionValidator()
    {
        RuleFor(x => x.Reason)
            .IsInEnum()
            .WithMessage($"Reason must be one of: {string.Join(", ", Enum.GetNames<ExceptionReason>())}.");
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
