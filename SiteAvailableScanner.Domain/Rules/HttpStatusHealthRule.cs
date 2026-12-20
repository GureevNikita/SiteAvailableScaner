using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверяет код ответа http (по HealthPolicy)
/// </summary>
public class HttpStatusHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        if (probeOutcome.NetworkFailure is not null)
            return new RuleEvaluation(CheckStatus.Available);

        if (probeOutcome.StatusCode is not { } code)
            return new RuleEvaluation(CheckStatus.Unavailable, FailureReason.InvalidResponse);

        if (!healthPolicy.ExpectedStatusCodes.Contains(code))
            return new RuleEvaluation(CheckStatus.Unavailable, FailureReason.UnexpectedStatusCode);

        return new RuleEvaluation(CheckStatus.Available);
    }
}
