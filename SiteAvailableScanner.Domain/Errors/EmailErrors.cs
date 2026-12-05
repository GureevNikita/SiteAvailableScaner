using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class EmailErrors
{
    public static readonly DomainError Empty =
        new("Email.Empty", "Email address cannot be empty.");

    public static readonly DomainError InvalidFormat =
        new("Email.InvalidFormat", "Email address has an invalid format.");
}