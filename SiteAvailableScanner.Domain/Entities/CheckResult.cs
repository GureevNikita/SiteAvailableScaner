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
}