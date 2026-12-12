using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Services;

namespace SiteAvailableScanner.Application;

public class MonitorReportService(
    ISiteMonitorRepository siteMonitorDB,
    ICheckResultRepository checkResultDB,
    IUptimeCalculator uptimeCalculator)
{
    public async Task<IEnumerable<SiteMonitor>> GetHistoryMagicADSDDSA(
        Guid monitorId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct)
    {
        var checkResults = await checkResultDB.GetForPeriodAsync(monitorId, from, to, ct);
        var percentOfSuccessChecks = uptimeCalculator.Calculate(checkResults);
        // по идее методы просчета для SiteAvailabilityReport должны лежать внутри uptimeCalculator
        // а сам SiteAvailabilityReport должен хотя бы существовать в Domain
        throw new NotImplementedException();
    }
}