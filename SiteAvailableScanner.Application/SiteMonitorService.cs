using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Application.Models;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Application;


public class SiteMonitorService(IUserRepository users, ISiteMonitorRepository monitors)
{
    public async Task<Result<SiteMonitor>> CreateMonitorAsync(
        Guid ownerId,
        MonitorSettings settings,
        CancellationToken ct = default)
    {
        if (await users.GetUserByIdAsync(ownerId, ct) is null)
            return Result<SiteMonitor>.Failure(ApplicationErrors.UserNotFound);

        var result = SiteMonitor.Create(
            settings.Name, settings.Url, ownerId,
            settings.CheckInterval, settings.Timeout,
            settings.HealthPolicy, settings.NotificationTransitions);

        if (result.IsSuccess)
            await monitors.AddAsync(result.Value, ct);

        return result;
    }
    
    public async Task<Result<SiteMonitor>> GetMonitorAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default)
    {
        var monitor = await monitors.GetByIdAsync(ownerId, monitorId, ct);
        return monitor is null
            ? Result<SiteMonitor>.Failure(ApplicationErrors.MonitorNotFound)
            : Result<SiteMonitor>.Success(monitor);
    }
    
    public Task<IReadOnlyList<SiteMonitor>> GetMonitorListAsync(Guid ownerId, CancellationToken ct = default)
        => monitors.GetSiteMonitorsListByOwnerAsync(ownerId, ct);


    public Task<Result> ChangeAsync(Guid ownerId, Guid monitorId, MonitorSettings settings,
        CancellationToken ct = default)
        => ChangeAsync(ownerId, monitorId,
            monitor => monitor.UpdateSettings(
                settings.Name, settings.Url, settings.CheckInterval,
                settings.Timeout, settings.HealthPolicy,
                settings.NotificationTransitions),
            ct);
    
    public Task<Result> PauseMonitorAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default) =>
        ChangeAsync(ownerId, monitorId, monitor =>
        {
            monitor.Pause();
            return Result.Success();
        }, ct);
    
    public Task<Result> ResumeMonitorAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default) =>
        ChangeAsync(ownerId, monitorId, monitor =>
        {
            monitor.Resume();
            return Result.Success();
        }, ct);
    
    public async Task<Result> DeleteAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default)
    {
        var monitor = await monitors.GetByIdAsync(ownerId, monitorId, ct);
        if (monitor is null)
            return Result.Failure(ApplicationErrors.MonitorNotFound);

        await monitors.DeleteAsync(monitor, ct);
        return Result.Success();
    }
    
    private async Task<Result> ChangeAsync(
        Guid ownerId, Guid monitorId, Func<SiteMonitor, Result> change,
        CancellationToken ct)
    {
        var monitor = await monitors.GetByIdAsync(ownerId, monitorId, ct);
        if (monitor is null)
            return Result.Failure(ApplicationErrors.MonitorNotFound);

        var result = change(monitor);
        if (result.IsSuccess)
            await monitors.UpdateAsync(monitor, ct);

        return result;
    }
}