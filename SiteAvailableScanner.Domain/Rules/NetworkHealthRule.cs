using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверка сетевых сбоев (падение по тайм-ауту например)
/// </summary>
public class NetworkHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        throw new NotImplementedException();
    }
}