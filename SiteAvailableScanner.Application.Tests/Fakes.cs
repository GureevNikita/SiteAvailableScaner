using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application.Tests;

// Простые реализации интерфейсов Application

public class InMemoryUserRepository : IUserRepository
{
    public Dictionary<Guid, User> Users { get; } = new();
    public int UpdateCount { get; private set; }
    public int DeleteCount { get; private set; }
    
    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<User>>(Users.Values.ToList());

    public Task<User?> GetUserByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Users.GetValueOrDefault(id));

    public Task AddAsync(User user, CancellationToken ct)
    {
        Users[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user, CancellationToken ct)
    {
        Users[user.Id] = user;
        UpdateCount++;
        return Task.CompletedTask;
    }
    
    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        Users.Remove(id);
        DeleteCount++;
        return Task.CompletedTask;
    }
}

public class InMemorySiteMonitorRepository : ISiteMonitorRepository
{
    public List<SiteMonitor> Monitors { get; } = [];
    public int UpdateCount { get; private set; }

    public Task<SiteMonitor?> GetByIdAsync(Guid ownerId, Guid monitorId, CancellationToken ct) =>
        Task.FromResult(Monitors.FirstOrDefault(m => m.UserId == ownerId && m.Id == monitorId));

    public Task<IReadOnlyList<SiteMonitor>> GetSiteMonitorsListByOwnerAsync(Guid ownerId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SiteMonitor>>(Monitors.Where(m => m.UserId == ownerId).ToList());

    public Task<IReadOnlyList<SiteMonitor>> GetDueForCheckAsync(DateTimeOffset now, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SiteMonitor>>(Monitors.Where(m => m.IsDueForCheck(now)).ToList());

    public Task AddAsync(SiteMonitor monitor, CancellationToken ct)
    {
        Monitors.Add(monitor);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(SiteMonitor monitor, CancellationToken ct)
    {
        UpdateCount++;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(SiteMonitor monitor, CancellationToken ct)
    {
        Monitors.Remove(monitor);
        return Task.CompletedTask;
    }
}

public class InMemoryCheckResultRepository : ICheckResultRepository
{
    public List<CheckResult> Results { get; } = [];

    public Task<IReadOnlyList<CheckResult>> GetForPeriodAsync(
        Guid monitorId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CheckResult>>(Results
            .Where(r => r.SiteMonitorId == monitorId && r.CheckedAt >= from && r.CheckedAt <= to)
            .ToList());
}

/// отвечает тем, что задано в Respond
public class FakeSiteProbe : ISiteProbe
{
    public Func<Uri, ProbeOutcome> Respond { get; set; } = _ => TestData.Ok();
    public List<Uri> ProbedUrls { get; } = [];

    public Task<ProbeOutcome> ProbeAsync(Uri url, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        lock (ProbedUrls)
            ProbedUrls.Add(url);

        return Task.FromResult(Respond(url));
    }
}

public class SpyMonitorCheckWriter : IMonitorCheckWriter
{
    public List<CheckResult> Saved { get; } = [];

    public Task SaveAsync(SiteMonitor monitor, CheckResult result, CancellationToken ct)
    {
        lock (Saved)
            Saved.Add(result);

        return Task.CompletedTask;
    }
}

public class SpyNotificationSender : INotificationSender
{
    public List<StatusTransition> Sent { get; } = [];
    public Exception? FailWith { get; set; }

    public Task SendAsync(User recipient, SiteMonitor monitor, StatusTransition transition, CancellationToken ct)
    {
        if (FailWith is not null)
            throw FailWith;

        Sent.Add(transition);
        return Task.CompletedTask;
    }
}

public class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
