using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class SiteMonitorErrors
{
    public static Error EmptyName { get; } =
        new("SiteMonitor.EmptyName", "Monitor name cannot be empty.");

    public static Error NameTooLong { get; } =
        new("SiteMonitor.NameTooLong", "Monitor name is too long.");

    public static Error InvalidUrl { get; } =
        new("SiteMonitor.InvalidUrl", "URL must be an absolute URI.");

    public static Error InvalidCheckInterval { get; } =
        new("SiteMonitor.InvalidCheckInterval", "Check interval must be positive.");

    public static Error InvalidTimeout { get; } =
        new("SiteMonitor.InvalidTimeout", "Timeout must be positive.");

    public static Error NullHealthPolicy { get; } =
        new("SiteMonitor.NullHealthPolicy", "Health policy is required.");
}