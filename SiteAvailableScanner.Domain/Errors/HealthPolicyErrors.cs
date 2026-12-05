using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class HealthPolicyErrors
{
    public static DomainError NonPositiveThreshold { get; } =
        new("HealthPolicy.NonPositiveThreshold", "Slow response threshold must be greater than zero.");

    public static DomainError EmptyStatusCodes { get; } =
        new("HealthPolicy.EmptyStatusCodes", "At least one expected HTTP status code must be provided.");

    public static DomainError InvalidStatusCode { get; } =
        new("HealthPolicy.InvalidStatusCode", "HTTP status codes must be between 100 and 599.");
}