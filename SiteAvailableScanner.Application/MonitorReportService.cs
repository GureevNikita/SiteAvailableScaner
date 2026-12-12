using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.Reports;
using SiteAvailableScanner.Domain.Services;

namespace SiteAvailableScanner.Application;

public class MonitorReportService(
    ISiteMonitorRepository monitorsDb,
    ICheckResultRepository checkResultsDb,
    IUptimeCalculator uptimeCalculator)
{
    public async Task<Result<SiteAvailabilityReport>> GetAsync(
        Guid ownerId,
        Guid monitorId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct = default)
    {
        if (from >= to)
        {
            return Result<SiteAvailabilityReport>.Failure(
                ApplicationErrors.InvalidReportPeriod);
        }


        var monitor = await monitorsDb.GetByIdAsync(ownerId, monitorId, ct);
        if (monitor is null)
            return Result<SiteAvailabilityReport>.Failure(ApplicationErrors.MonitorNotFound);

        var checkResults = await checkResultsDb.GetForPeriodAsync(monitor.Id, from, to, ct);
        var resultArray = checkResults.ToArray(); // пока так, лень исправлять
        
        var failureCount = resultArray.Count(result => result.Status == CheckStatus.Unavailable);
        
        var uptimePercent = resultArray.Length == 0 ? 0 : uptimeCalculator.CalculateUptimePercent(resultArray);
        
        var averageResponseTime = uptimeCalculator.CalculateAverageResponseTime(resultArray);
        
        var lastStatus = uptimeCalculator.GetLastStatus(resultArray);
        
        var report = new SiteAvailabilityReport(
            CheckCount: resultArray.Length,
            FailureCount: failureCount,
            UptimePercent: uptimePercent,
            AverageResponseTimeMs: averageResponseTime?.TotalMilliseconds,
            LastStatus: lastStatus);

        return Result<SiteAvailabilityReport>.Success(report);
    }
}