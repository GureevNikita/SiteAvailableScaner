using SiteAvailableScanner.Domain.Enums;

namespace SiteAvailableScanner.Domain.Entities;

public class CheckResult
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid SiteMonitorId { get; }

    public CheckStatus Status { get; }
    public DateTimeOffset CheckedAt { get; }
    public TimeSpan ResponseTime { get; }
    public FailureReason? FailureReason { get; }

    public CheckResult(
        Guid siteMonitorId, 
        CheckStatus status, 
        DateTimeOffset checkedAt, 
        TimeSpan responseTime,
        FailureReason? failureReason = null)
    {
        SiteMonitorId = siteMonitorId;
        Status = status;
        CheckedAt = checkedAt;
        ResponseTime = responseTime;
        FailureReason = failureReason;
    }
    private CheckResult(
        Guid id,
        Guid siteMonitorId,
        CheckStatus status,
        DateTimeOffset checkedAt,
        TimeSpan responseTime,
        FailureReason? failureReason)
    {
        Id = id;
        SiteMonitorId = siteMonitorId;
        Status = status;
        CheckedAt = checkedAt;
        ResponseTime = responseTime;
        FailureReason = failureReason;
    }
    public static CheckResult Restore(
        Guid id, Guid siteMonitorId, CheckStatus status,
        DateTimeOffset checkedAt, TimeSpan responseTime, FailureReason? failureReason)
        => new(id, siteMonitorId, status, checkedAt, responseTime, failureReason);
}