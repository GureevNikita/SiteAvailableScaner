using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.ValueObjects;

public readonly record struct StatusTransition
{
    public CheckStatus From { get; }
    public CheckStatus To { get; }

    private StatusTransition(CheckStatus from, CheckStatus to)
    {
        From = from;
        To = to;
    }

    public static Result<StatusTransition> Create(CheckStatus from, CheckStatus to)
    {
        return from == to
            ? Result<StatusTransition>.Failure(StatusTransitionErrors.SameStatus)
            : Result<StatusTransition>.Success(new StatusTransition(from, to));
    }
}