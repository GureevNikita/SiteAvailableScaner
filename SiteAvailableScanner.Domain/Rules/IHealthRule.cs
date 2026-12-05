using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Абстракция способа определения доступности сайта
/// </summary>
public interface IHealthRule
{
    RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy);
}