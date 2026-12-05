using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверка времени ответа по HealthPolicy
/// </summary>
public class ResponseTimeHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        throw new NotImplementedException();
    }
}