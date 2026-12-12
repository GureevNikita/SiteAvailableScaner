using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class SiteMonitorErrors
{
    public static DomainError EmptyName { get; } =
        new("SiteMonitor.EmptyName", "Monitor name cannot be empty.");

    public static DomainError NameTooLong { get; } =
        new("SiteMonitor.NameTooLong", "Monitor name is too long.");

    public static DomainError InvalidUrl { get; } =
        new("SiteMonitor.InvalidUrl", "URL must be an absolute URI.");

    public static DomainError InvalidCheckInterval { get; } =
        new("SiteMonitor.InvalidCheckInterval", "Check interval must be positive.");

    public static DomainError InvalidTimeout { get; } =
        new("SiteMonitor.InvalidTimeout", "Timeout must be positive.");

    public static DomainError NullHealthPolicy { get; } =
        new("SiteMonitor.NullHealthPolicy", "Health policy is required.");
}