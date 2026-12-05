using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Абстракция 
/// </summary>
public interface IHealthRule
{
    RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy);
}