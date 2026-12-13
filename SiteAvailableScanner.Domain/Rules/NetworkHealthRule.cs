using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Rules;

/// <summary>
/// Проверка сетевых сбоев (падение по тайм-ауту например)
/// </summary>
public class NetworkHealthRule : IHealthRule
{
    public RuleEvaluation Evaluate(ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        // сетевой сбой -> сайт недоступен
        if (probeOutcome.NetworkFailure is { } failure)
            return new RuleEvaluation(CheckStatus.Unavailable, failure);

        return new RuleEvaluation(CheckStatus.Available);
    }
}
