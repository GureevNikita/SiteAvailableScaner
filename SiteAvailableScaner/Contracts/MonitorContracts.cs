using SiteAvailableScanner.Application;
using SiteAvailableScanner.Application.Models;
using SiteAvailableScanner.Domain.Entities;
using SiteAvailableScanner.Domain.Enums;
using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScaner.Contracts;

public record TransitionDto(CheckStatus From, CheckStatus To);

public record MonitorRequest(
    string Name,
    string Url,
    int CheckIntervalSeconds,
    int TimeoutSeconds,
    int SlowResponseThresholdMs,
    int[]? ExpectedStatusCodes,
    TransitionDto[]? NotifyOn)
{
    public Result<MonitorSettings> ToSettings()
    {
        if (!Uri.TryCreate(Url, UriKind.Absolute, out var uri))
            return Result<MonitorSettings>.Failure(SiteMonitorErrors.InvalidUrl);

        var policy = HealthPolicy.Create(
            TimeSpan.FromMilliseconds(SlowResponseThresholdMs), ExpectedStatusCodes);
        if (policy.IsFailure)
            return Result<MonitorSettings>.Failure(policy.Error);

        var transitions = new List<StatusTransition>();
        foreach (var (from, to) in NotifyOn?.Select(t => (t.From, t.To)) ?? AllTransitions())
        {
            var transition = StatusTransition.Create(from, to);
            if (transition.IsFailure)
                return Result<MonitorSettings>.Failure(transition.Error);

            transitions.Add(transition.Value);
        }

        return Result<MonitorSettings>.Success(new MonitorSettings(
            Name,
            uri,
            TimeSpan.FromSeconds(CheckIntervalSeconds),
            TimeSpan.FromSeconds(TimeoutSeconds),
            policy.Value,
            transitions));
    }

    private static IEnumerable<(CheckStatus, CheckStatus)> AllTransitions() =>
        from f in Enum.GetValues<CheckStatus>()
        from t in Enum.GetValues<CheckStatus>()
        where f != t
        select (f, t);
}

public record MonitorResponse(
    Guid Id,
    string Name,
    string Url,
    double CheckIntervalSeconds,
    double TimeoutSeconds,
    double SlowResponseThresholdMs,
    int[] ExpectedStatusCodes,
    TransitionDto[] NotifyOn,
    bool IsPaused,
    CheckStatus? LastStatus,
    DateTimeOffset? LastCheckedAt)
{
    public static MonitorResponse From(SiteMonitor m) => new(
        m.Id,
        m.Name,
        m.Url.ToString(),
        m.CheckInterval.TotalSeconds,
        m.Timeout.TotalSeconds,
        m.HealthPolicy.SlowResponseThreshold.TotalMilliseconds,
        m.HealthPolicy.ExpectedStatusCodes.Order().ToArray(),
        m.NotifiableStatusTransitions.Select(t => new TransitionDto(t.From, t.To)).ToArray(),
        m.IsPaused,
        m.LastCheckResult?.Status,
        m.LastCheckResult?.CheckedAt);
}

public record CheckResultResponse(
    Guid Id,
    CheckStatus Status,
    DateTimeOffset CheckedAt,
    double ResponseTimeMs,
    FailureReason? FailureReason)
{
    public static CheckResultResponse From(CheckResult r) =>
        new(r.Id, r.Status, r.CheckedAt, r.ResponseTime.TotalMilliseconds, r.FailureReason);
}
