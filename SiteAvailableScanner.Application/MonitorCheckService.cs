using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Services;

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
    public async Task CheckDueMonitorsAsync(CancellationToken ct = default) 
    {
        var now = clock.GetUtcNow();
        // проверить все мониторы у которых сейчас пришло время провериться
        var due = await monitors.GetDueForCheckAsync(clock.GetUtcNow(), ct);
        foreach (var monitor in due)
        {
            ct.ThrowIfCancellationRequested();

            if (!monitor.IsDueForCheck(now))
                continue;

            await CheckOneAsync(monitor, ct);
        }
    }

    private async Task CheckOneAsync(SiteMonitor monitor, CancellationToken ct)
    {
        var outcome = await probe.ProbeAsync(monitor.Url, monitor.Timeout, ct);
        var result = calculator.Calculate(monitor.Id, outcome, monitor.HealthPolicy);

        var transition = monitor.ApplyCheckResult(result);
        await writer.SaveAsync(monitor, result, ct);

        if (transition is not { } change || !monitor.ShouldNotify(change))
            return;

        var owner = await users.GetByIdAsync(monitor.UserId, ct);
        if (owner is null || owner.Emails.Count == 0)
            return;

        await notifications.SendAsync(owner, monitor, change, ct);
    }
}
