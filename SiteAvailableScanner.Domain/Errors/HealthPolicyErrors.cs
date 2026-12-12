using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class HealthPolicyErrors
{
    public static Error NonPositiveThreshold { get; } =
        new("HealthPolicy.NonPositiveThreshold", "Slow response threshold must be greater than zero.");

    public static Error EmptyStatusCodes { get; } =
        new("HealthPolicy.EmptyStatusCodes", "At least one expected HTTP status code must be provided.");

    public static Error InvalidStatusCode { get; } =
        new("HealthPolicy.InvalidStatusCode", "HTTP status codes must be between 100 and 599.");
}