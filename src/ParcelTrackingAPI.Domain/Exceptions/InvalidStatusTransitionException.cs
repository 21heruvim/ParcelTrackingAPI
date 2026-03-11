using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Domain.Exceptions;

public class InvalidStatusTransitionException : DomainException
{
    public ParcelStatus From { get; }
    public ParcelStatus To { get; }

    public InvalidStatusTransitionException(ParcelStatus from, ParcelStatus to)
        : base($"Invalid status transition from '{from}' to '{to}'.")
    {
        From = from;
        To = to;
    }
}
