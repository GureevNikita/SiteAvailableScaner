namespace SiteAvailableScanner.Application.Errors;

internal static class ApplicationErrors
{
    internal static readonly Domain.Results.Error UserNotFound =
        new("User.NotFound", "User was not found.");
    
    internal static readonly Domain.Results.Error UserAlreadyExists = 
        new("User.AlreadyExists", "User was already exists.");

    internal static readonly Domain.Results.Error MonitorNotFound =
        new("Monitor.NotFound", "Monitor was not found.");

    internal static readonly Domain.Results.Error InvalidReportPeriod =
        new("Report.InvalidPeriod", "The end must be later than the start.");
}