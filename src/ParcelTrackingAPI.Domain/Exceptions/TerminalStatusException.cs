using ParcelTrackingAPI.Domain.Enums;

namespace ParcelTrackingAPI.Domain.Exceptions;

public class TerminalStatusException : DomainException
{
    public ParcelStatus Status { get; }

    public TerminalStatusException(ParcelStatus status)
        : base($"Parcel is in terminal status '{status}' and cannot be modified.")
    {
        Status = status;
    }
}
