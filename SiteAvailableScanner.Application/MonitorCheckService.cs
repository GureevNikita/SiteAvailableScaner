using Microsoft.Extensions.Logging;
using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.Services;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application;

public class MonitorCheckService(
    ISiteMonitorRepository monitors,
    IUserRepository users,
    ISiteProbe probe,
    AvailabilityCalculator calculator,
    IMonitorCheckWriter writer,
    INotificationSender notifications,
    TimeProvider clock,
    ILogger<MonitorCheckService> logger) : IMonitorCheckService
{
    public async Task CheckDueMonitorsAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        
        var dueMonitors = await monitors.GetDueForCheckAsync(now, ct);
        logger.LogDebug("Found {Count} monitors due for check", dueMonitors.Count);

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = 1,
            CancellationToken = ct
        };

        await Parallel.ForEachAsync(dueMonitors, parallelOptions, async (monitor, token) =>
        {
            if (!monitor.IsDueForCheck(now))
                return;
            
            try
            {
                await CheckOneAsync(monitor, token);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Check of monitor {MonitorId} ({Url}) failed", monitor.Id, monitor.Url);
            }
        });
    }

    public async Task<Result<CheckResult>> CheckOneMonitorAsync(
        Guid ownerId,
        Guid monitorId,
        CancellationToken ct = default)
    {
        var monitor = await monitors.GetByIdAsync(ownerId, monitorId, ct);

        if (monitor is null)
        {
            logger.LogWarning("Monitor {MonitorId} of user {OwnerId} not found", monitorId, ownerId);
            return Result<CheckResult>.Failure(ApplicationErrors.MonitorNotFound);
        }

        var checkResult = await CheckOneAsync(monitor, ct);

        return Result<CheckResult>.Success(checkResult);
    }

    private async Task<CheckResult> CheckOneAsync(SiteMonitor monitor, CancellationToken ct)
    {
        var outcome = await probe.ProbeAsync(monitor.Url, monitor.Timeout, ct);
        var checkResult = calculator.Calculate(monitor.Id, outcome, monitor.HealthPolicy);
        var transition = monitor.ApplyCheckResult(checkResult);

        logger.LogInformation(
            "Monitor {MonitorId} ({Url}) checked: {Status}, {ResponseTimeMs} ms, failure: {FailureReason}",
            monitor.Id, monitor.Url, checkResult.Status,
            checkResult.ResponseTime.TotalMilliseconds, checkResult.FailureReason);
        
        await writer.SaveAsync(monitor, checkResult, ct);
        await NotifyIfNeededAsync(monitor, transition, ct);

        return checkResult;
    }

    private async Task NotifyIfNeededAsync(
        SiteMonitor monitor,
        StatusTransition? transition,
        CancellationToken ct)
    {
        if (transition is not { } change)
            return;

        logger.LogInformation(
            "Monitor {MonitorId} status changed: {From} -> {To}", monitor.Id, change.From, change.To);

        if (!monitor.ShouldNotify(change))
            return;

        var owner = await users.GetUserByIdAsync(monitor.UserId, ct);

        if (owner is null || owner.Emails.Count == 0)
        {
            logger.LogWarning(
                "Notification for monitor {MonitorId} skipped: user {UserId} not found or has no emails",
                monitor.Id, monitor.UserId);
            return;
        }

        try
        {
            await notifications.SendAsync(owner, monitor, change, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Failed to send notification for monitor {MonitorId}", monitor.Id);
        }
    }
}
