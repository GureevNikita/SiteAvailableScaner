using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class SiteMonitor
{
    public Guid Id { get; } = Guid.NewGuid();
    public Guid UserId { get; }
    public string Name { get; }
    public Uri Url { get; }
    public LastCheckSnapshot? LastCheckResult { get; private set; }
    public TimeSpan CheckInterval { get; }
    public TimeSpan Timeout { get; }

    public HealthPolicy HealthPolicy { get; }

    //public CheckStatus? CurrentStatus { get; }
    public IReadOnlyCollection<StatusTransition> NotifiableStatusTransitions { get; }

    //public DateTimeOffset LastCheckedAt { get; }
    public bool IsPaused { get; }


    public List<Subscription_WILL_BE_DELETED> Subscriptions_WILL_BE_DELETED { get; set; } = [];
}