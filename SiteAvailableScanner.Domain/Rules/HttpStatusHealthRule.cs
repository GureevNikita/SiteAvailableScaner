using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверяет код ответа http (по HealthPolicy)
/// </summary>
public class HttpStatusHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        throw new NotImplementedException();
    }
}