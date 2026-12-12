using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class StatusTransitionErrors
{
    public static Error SameStatus { get; } =
        new(
            "StatusTransition.SameStatus",
            "Status transition cannot have the same source and target status.");
}