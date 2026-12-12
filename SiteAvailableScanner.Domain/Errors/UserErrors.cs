using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class UserErrors
{
    public static DomainError EmptyUsername { get; } =
        new("User.EmptyUsername", "Username cannot be empty.");

    public static DomainError UsernameTooLong { get; } =
        new("User.UsernameTooLong", "Username is too long.");

    public static DomainError DuplicateEmail { get; } =
        new("User.DuplicateEmail", "This email address is already added.");

    public static DomainError EmailNotFound { get; } =
        new("User.EmailNotFound", "Email address was not found.");
}