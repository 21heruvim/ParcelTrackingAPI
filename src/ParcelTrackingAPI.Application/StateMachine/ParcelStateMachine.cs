using ParcelTrackingAPI.Domain.Enums;
using ParcelTrackingAPI.Domain.Exceptions;

namespace ParcelTrackingAPI.Application.StateMachine;

public static class ParcelStateMachine
{
    private static readonly HashSet<ParcelStatus> TerminalStatuses =
    [
        ParcelStatus.Delivered,
        ParcelStatus.Returned
    ];

    private static readonly Dictionary<ParcelStatus, HashSet<ParcelStatus>> AllowedTransitions = new()
    {
        [ParcelStatus.LabelCreated] = [ParcelStatus.PickedUp, ParcelStatus.Exception],
        [ParcelStatus.PickedUp] = [ParcelStatus.InTransit, ParcelStatus.Exception],
        [ParcelStatus.InTransit] = [ParcelStatus.OutForDelivery, ParcelStatus.Exception],
        [ParcelStatus.OutForDelivery] = [ParcelStatus.Delivered, ParcelStatus.Exception],
        [ParcelStatus.Exception] = [ParcelStatus.Returned],
        [ParcelStatus.Delivered] = [],
        [ParcelStatus.Returned] = []
    };

    public static void ValidateTransition(ParcelStatus from, ParcelStatus to)
    {
        if (TerminalStatuses.Contains(from))
            throw new TerminalStatusException(from);

        if (!AllowedTransitions.TryGetValue(from, out var allowed) || !allowed.Contains(to))
            throw new InvalidStatusTransitionException(from, to);
    }

    public static bool IsTerminal(ParcelStatus status) => TerminalStatuses.Contains(status);

    public static IReadOnlySet<ParcelStatus> GetAllowedTransitions(ParcelStatus from)
        => AllowedTransitions.TryGetValue(from, out var allowed)
            ? allowed
            : new HashSet<ParcelStatus>();
}
