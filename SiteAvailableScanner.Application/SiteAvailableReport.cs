using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScanner.Domain;

public class SiteAvailableReport
{
    CheckResult LastCheckResult { get; set; }
    SiteMonitor SiteMonitor { get; set; }
    TimeSpan СheckPeriod { get; set; }
}