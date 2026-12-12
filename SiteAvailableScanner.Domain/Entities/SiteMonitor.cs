using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class SiteMonitor
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; private set; }
    public Uri Url { get; private set; }

    public Guid UserId { get; }

    public LastCheckSnapshot? LastCheckResult { get; private set; }

    public TimeSpan CheckInterval { get; private set; }
    public TimeSpan Timeout { get; private set; }

    public HealthPolicy HealthPolicy { get; private set; }
    public HashSet<StatusTransition> NotifiableStatusTransitions { get; private set; }

    public bool IsPaused { get; private set; }

    private SiteMonitor(
        Guid id,
        string name,
        Uri url,
        Guid userId,
        TimeSpan checkInterval,
        TimeSpan timeout,
        HealthPolicy healthPolicy,
        IEnumerable<StatusTransition> notifiableStatusTransitions)
    {
        Id = id;
        Name = name;
        Url = url;
        UserId = userId;
        CheckInterval = checkInterval;
        Timeout = timeout;
        HealthPolicy = healthPolicy;
        NotifiableStatusTransitions = notifiableStatusTransitions.ToHashSet();
    }

    public static Result<SiteMonitor> Create(
        string name,
        Uri url,
        Guid userId,
        TimeSpan checkInterval,
        TimeSpan timeout,
        HealthPolicy healthPolicy,
        IEnumerable<StatusTransition>? notifiableStatusTransitions = null) // список переходов по умолчанию будет
    {
        throw new NotImplementedException();
    }
    
    /// <summary>Только для восстановления из хранилища. Валидацию не выполняет.</summary>
    public static SiteMonitor Restore(
        Guid id,
        Guid userId,
        string name,
        Uri url,
        TimeSpan checkInterval,
        TimeSpan timeout,
        HealthPolicy healthPolicy,
        IEnumerable<StatusTransition> notifiableStatusTransitions,
        bool isPaused,
        LastCheckSnapshot? lastCheckResult)
    {
        return new SiteMonitor(id, name, url, userId, checkInterval, timeout,
            healthPolicy, notifiableStatusTransitions)
        {
            IsPaused = isPaused,
            LastCheckResult = lastCheckResult
        };
    }

    public Result UpdateSettings(
        string name,
        Uri url,
        TimeSpan checkInterval,
        TimeSpan timeout,
        HealthPolicy healthPolicy,
        IEnumerable<StatusTransition> notifiableStatusTransitions)
    {
        throw new NotImplementedException();
    }

    public void Pause() => throw new NotImplementedException();
    public void Resume() => throw new NotImplementedException();

    public bool ShouldNotify(StatusTransition statusTransition) => throw new NotImplementedException();
    public bool IsDueForCheck(DateTimeOffset utcNow) => throw new NotImplementedException();

    public StatusTransition? ApplyCheckResult(CheckResult result) => throw new NotImplementedException();
}