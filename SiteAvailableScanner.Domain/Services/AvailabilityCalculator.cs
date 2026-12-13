using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Rules;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Services;

/// <summary>
/// Превращает "сырой" ProbeOutcome в CheckResult.
/// Каждое правило выносит свой вердикт, итоговым становится самый плохой:
/// Unavailable хуже Slowed, Slowed хуже Available.
/// </summary>
public class AvailabilityCalculator
{
    private readonly IReadOnlyCollection<IHealthRule> _rules; // Для DI

    public AvailabilityCalculator(IEnumerable<IHealthRule> rules)
    {
        _rules = rules.ToArray();
    }

    public CheckResult Calculate(Guid siteMonitorId, ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        ArgumentNullException.ThrowIfNull(probeOutcome);
        ArgumentNullException.ThrowIfNull(healthPolicy);

        var worst = new RuleEvaluation(CheckStatus.Available);

        foreach (var rule in _rules)
        {
            var evaluation = rule.Evaluate(probeOutcome, healthPolicy);

            if (Severity(evaluation.CheckStatus) > Severity(worst.CheckStatus))
                worst = evaluation;
        }

        return new CheckResult(
            siteMonitorId,
            worst.CheckStatus,
            probeOutcome.CheckedAt,
            probeOutcome.ResponseTime,
            worst.FailureReason);
    }

    // чем больше число, тем хуже статус
    private static int Severity(CheckStatus status) => status switch
    {
        CheckStatus.Available => 0,
        CheckStatus.Slowed => 1,
        CheckStatus.Unavailable => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };
}
