using SiteAvailableScanner.Application.Errors;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Application;


public class SiteMonitorService(IUserRepository users, ISiteMonitorRepository monitors)
{
    // создает монитор и записывает его в DB 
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
    
    // получает список мониторов юзера из DB
    public Task<IReadOnlyList<SiteMonitor>> GetMonitorListAsync(Guid ownerId, CancellationToken ct = default)
        => monitors.GetSiteMonitorsListByOwnerAsync(ownerId, ct);

    // меняет монитор из DB
    public Task<Result> ChangeAsync(Guid ownerId, Guid monitorId, MonitorSettings settings,
        CancellationToken ct = default)
        => ChangeAsync(ownerId, monitorId,
            monitor => monitor.UpdateSettings(
                settings.Name, settings.Url, settings.CheckInterval,
                settings.Timeout, settings.HealthPolicy,
                settings.NotificationTransitions),
            ct);

    // ставит на паузу монитор из DB
    public Task<Result> PauseMonitorAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default) =>
        ChangeAsync(ownerId, monitorId, monitor =>
        {
            monitor.Pause();
            return Result.Success();
        }, ct);
    
    // снимает с паузы монитор из DB
    public Task<Result> ResumeMonitorAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default) =>
        ChangeAsync(ownerId, monitorId, monitor =>
        {
            monitor.Resume();
            return Result.Success();
        }, ct);

    // удаляет монитор из DB
    public async Task<Result> DeleteAsync(
        Guid ownerId, Guid monitorId, CancellationToken ct = default)
    {
        var monitor = await monitors.GetByIdAsync(ownerId, monitorId, ct);
        if (monitor is null)
            return Result.Failure(ApplicationErrors.MonitorNotFound);

        await monitors.DeleteAsync(monitor, ct);
        return Result.Success();
    }
    
    // вспомогательный метод для DRY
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