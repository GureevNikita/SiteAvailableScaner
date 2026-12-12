using SiteAvailableScanner.Domain.Results;

namespace SiteAvailableScanner.Domain.Errors;

public static class UserErrors
{
    public static Error EmptyUsername { get; } =
        new("User.EmptyUsername", "Username cannot be empty.");

    public static Error UsernameTooLong { get; } =
        new("User.UsernameTooLong", "Username is too long.");

    public static Error DuplicateEmail { get; } =
        new("User.DuplicateEmail", "This email address is already added.");

    public static Error EmailNotFound { get; } =
        new("User.EmailNotFound", "Email address was not found.");
}