using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.Reports;

public sealed record SiteAvailabilityReport(
    int CheckCount,
    int FailureCount,
    double UptimePercent,
    double? AverageResponseTimeMs,
    CheckStatus? LastStatus)
{
    public double FailurePercent => CheckCount == 0 ? 0 : FailureCount * 100.0 / CheckCount;
}