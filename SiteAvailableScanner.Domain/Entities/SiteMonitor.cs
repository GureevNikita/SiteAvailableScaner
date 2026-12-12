using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class SiteMonitor
{
    private const int MaxNameLength = 100;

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
        IEnumerable<StatusTransition>? notifiableStatusTransitions = null)
    {
        var validation = ValidateParameters(name, url, checkInterval, timeout, healthPolicy);
        if (validation.IsFailure)
            return Result<SiteMonitor>.Failure(validation.Error);

        var transitions = notifiableStatusTransitions?.ToList() ?? GetDefaultTransitions().ToList();

        var monitor = new SiteMonitor(
            Guid.NewGuid(),
            name.Trim(),
            url,
            userId,
            checkInterval,
            timeout,
            healthPolicy,
            transitions);

        return Result<SiteMonitor>.Success(monitor);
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
        var validation = ValidateParameters(name, url, checkInterval, timeout, healthPolicy);
        if (validation.IsFailure)
            return validation;

        Name = name.Trim();
        Url = url;
        CheckInterval = checkInterval;
        Timeout = timeout;
        HealthPolicy = healthPolicy;
        NotifiableStatusTransitions = notifiableStatusTransitions.ToHashSet();

        return Result.Success();
    }

    public void Pause() => IsPaused = true;

    public void Resume() => IsPaused = false;

    public bool ShouldNotify(StatusTransition statusTransition) =>
        NotifiableStatusTransitions.Contains(statusTransition);

    public bool IsDueForCheck(DateTimeOffset utcNow)
    {
        if (IsPaused)
            return false;

        if (LastCheckResult is null)
            return true;

        return utcNow >= LastCheckResult.CheckedAt + CheckInterval;
    }

    public StatusTransition? ApplyCheckResult(CheckResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var previousStatus = LastCheckResult?.Status;
        LastCheckResult = new LastCheckSnapshot(result.Status, result.CheckedAt, result.ResponseTime);

        if (previousStatus is null || previousStatus == result.Status)
            return null;

        var transitionResult = StatusTransition.Create(previousStatus.Value, result.Status);
        return transitionResult.IsSuccess ? transitionResult.Value : null;
    }

    private static Result ValidateParameters(
        string name,
        Uri url,
        TimeSpan checkInterval,
        TimeSpan timeout,
        HealthPolicy healthPolicy)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Result.Failure(SiteMonitorErrors.EmptyName);

        if (name.Trim().Length > MaxNameLength)
            return Result.Failure(SiteMonitorErrors.NameTooLong);

        if (url is null || !url.IsAbsoluteUri)
            return Result.Failure(SiteMonitorErrors.InvalidUrl);

        if (checkInterval <= TimeSpan.Zero)
            return Result.Failure(SiteMonitorErrors.InvalidCheckInterval);

        if (timeout <= TimeSpan.Zero)
            return Result.Failure(SiteMonitorErrors.InvalidTimeout);

        if (healthPolicy is null)
            return Result.Failure(SiteMonitorErrors.NullHealthPolicy);

        return Result.Success();
    }

    private static IEnumerable<StatusTransition> GetDefaultTransitions()
    {
        var statuses = Enum.GetValues<CheckStatus>();

        foreach (var from in statuses)
        {
            foreach (var to in statuses)
            {
                if (from == to)
                    continue;

                var transition = StatusTransition.Create(from, to);
                if (transition.IsSuccess)
                    yield return transition.Value;
            }
        }
    }
}