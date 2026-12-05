using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class EmailErrors
{
    public static DomainError Empty { get; } =
        new("Email.Empty", "Email address cannot be empty.");

    public static DomainError InvalidFormat { get; } =
        new("Email.InvalidFormat", "Email address has an invalid format.");
}