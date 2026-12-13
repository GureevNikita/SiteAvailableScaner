using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверка времени ответа по HealthPolicy
/// </summary>
public class ResponseTimeHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        if (probeOutcome.ResponseTime > healthPolicy.SlowResponseThreshold)
            return new RuleEvaluation(CheckStatus.Slowed);

        return new RuleEvaluation(CheckStatus.Available);
    }
}
