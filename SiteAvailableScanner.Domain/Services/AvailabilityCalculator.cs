using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Rules;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Services;

public class AvailabilityCalculator
{
    
    private readonly IReadOnlyCollection<IHealthRule> _rules; // Для DI

    public AvailabilityCalculator(IEnumerable<IHealthRule> rules)
    {
        _rules = rules.ToArray();
    }
    
    public CheckResult Calculate(Guid siteMonitorId, ProbeOutcome probeOutcome, HealthPolicy healthPolicy)
    {
        throw new NotImplementedException();
    }
}