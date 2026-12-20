using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Application.Models;

public record MonitorSettings(
    string Name,
    Uri Url,
    TimeSpan CheckInterval,
    TimeSpan Timeout,
    HealthPolicy HealthPolicy,
    IReadOnlyCollection<StatusTransition> NotificationTransitions);