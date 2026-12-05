using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class HealthPolicyErrors
{
    public static readonly DomainError NonPositiveThreshold =
        new("HealthPolicy.NonPositiveThreshold", "Slow response threshold must be greater than zero.");

    public static readonly DomainError EmptyStatusCodes =
        new("HealthPolicy.EmptyStatusCodes", "At least one expected HTTP status code must be provided.");

    public static readonly DomainError InvalidStatusCode =
        new("HealthPolicy.InvalidStatusCode", "HTTP status codes must be between 100 and 599.");
}