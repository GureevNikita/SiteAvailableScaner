using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Application.Errors;

public static class ApplicationErrors
{
    public static Error UserNotFound { get; } =
        new("User.NotFound", "User was not found.");

    public static Error MonitorNotFound { get; } =
        new("Monitor.NotFound", "Monitor was not found.");

    public static Error InvalidReportPeriod { get; } =
        new("Report.InvalidPeriod", "The end of the period must be later than its start.");
}