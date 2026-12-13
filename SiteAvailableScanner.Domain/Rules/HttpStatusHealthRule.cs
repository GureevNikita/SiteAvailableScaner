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
        // ответа не было из-за сети - это забота NetworkHealthRule
        if (probeOutcome.NetworkFailure is not null)
            return new RuleEvaluation(CheckStatus.Available);

        // сети не упала, а кода ответа нет - ответ некорректный
        if (probeOutcome.StatusCode is not { } code)
            return new RuleEvaluation(CheckStatus.Unavailable, FailureReason.InvalidResponse);

        if (!healthPolicy.ExpectedStatusCodes.Contains(code))
            return new RuleEvaluation(CheckStatus.Unavailable, FailureReason.UnexpectedStatusCode);

        return new RuleEvaluation(CheckStatus.Available);
    }
}
