using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.Services;
using System.Threading.Tasks;

namespace SiteAvailableScanner.Application;

public class MonitorCheckService(
    ISiteMonitorRepository monitors,
    IUserRepository users,
    ISiteProbe probe,
    AvailabilityCalculator calculator,
    IMonitorCheckWriter writer,
    INotificationSender notifications,
    TimeProvider clock)
{
    
    // ПОКА БЕЗ ЛОГЕРА
    public async Task CheckDueMonitorsAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();

        // проверить все мониторы у которых сейчас пришло время провериться
        var dueMonitors = await monitors.GetDueForCheckAsync(now, ct);
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount,
            CancellationToken = ct
        };
        await Parallel.ForEachAsync(dueMonitors, parallelOptions, async (monitor, token) =>
        {
            if (!monitor.IsDueForCheck(now))
                return;
            await CheckOneAsync(monitor, token);
            
        });
    }

    private async Task CheckOneAsync(SiteMonitor monitor, CancellationToken ct)
    {
        var outcome = await probe.ProbeAsync(monitor.Url, monitor.Timeout, ct);
        var checkResult = calculator.Calculate(monitor.Id, outcome, monitor.HealthPolicy);

        var transition = monitor.ApplyCheckResult(checkResult);
        await writer.SaveAsync(monitor, checkResult, ct);

        if (transition is not { } change || !monitor.ShouldNotify(change))
            return;

        var owner = await users.GetUserByIdAsync(monitor.UserId, ct);
        if (owner is null || owner.Emails.Count == 0)
            return;

        await notifications.SendAsync(owner, monitor, change, ct);
    }
}