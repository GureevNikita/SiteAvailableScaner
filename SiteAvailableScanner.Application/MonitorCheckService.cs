using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.Services;
using System.Threading.Tasks;
using SiteAvailableScanner.Domain.ValueObjects;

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
    public async Task<Result<CheckResult>> CheckOneMonitorAsync(
        Guid ownerId,
        Guid monitorId,
        CancellationToken ct = default)
    {

        var monitor = await monitors.GetByIdAsync(
            ownerId,
            monitorId,
            ct);

        if (monitor is null)
        {
            return Result<CheckResult>.Failure(
                ApplicationErrors.MonitorNotFound);
        }
        var checkResult = await CheckOneAsync(monitor, ct);

        return Result<CheckResult>.Success(checkResult);
    }
    
    private async Task<CheckResult> CheckOneAsync(
        SiteMonitor monitor,
        CancellationToken ct)
    {
        var outcome = await probe.ProbeAsync(monitor.Url, monitor.Timeout, ct);
        var checkResult = calculator.Calculate(monitor.Id, outcome, monitor.HealthPolicy);
        var transition = monitor.ApplyCheckResult(checkResult);

        // writer должен сохранить CheckResult и SiteMonitor, желательно одной транзакцией
        await writer.SaveAsync(monitor, checkResult, ct);
        await NotifyIfNeededAsync(monitor, transition, ct);

        return checkResult;
    }
    
    private async Task NotifyIfNeededAsync(
        SiteMonitor monitor,
        StatusTransition? transition,
        CancellationToken ct)
    {
        // Первый результат или повтор того же статус не должен вызывать уведомлениу
        if (transition is not { } change)
            return;

        if (!monitor.ShouldNotify(change))
            return;

        var owner = await users.GetUserByIdAsync(monitor.UserId, ct);

        if (owner is null || owner.Emails.Count == 0)
            return;
        try
        {
            await notifications.SendAsync(owner, monitor, change, ct);
        }
        catch (AggregateException ex)
        {
            // отправка не удалась
        }
    }
}