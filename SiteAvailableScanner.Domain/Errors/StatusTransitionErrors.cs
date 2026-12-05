using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class StatusTransitionErrors
{
    public static DomainError SameStatus { get; } =
        new(
            "StatusTransition.SameStatus",
            "Status transition cannot have the same source and target status.");
}