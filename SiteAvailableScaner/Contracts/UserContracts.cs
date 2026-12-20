using SiteAvailableScanner.Domain.Entities;

namespace SiteAvailableScaner.Contracts;

public record CreateUserRequest(string Name, string[]? Emails);

public record ChangeUserNameRequest(string Name);

public record EmailRequest(string Email);

public record UserResponse(Guid Id, string Username, string[] Emails)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Username, user.Emails.Select(e => e.Value).ToArray());
}

public record UserSummary(Guid Id, string Username, string[] Emails)
{
    public static UserSummary From(User user) =>
        new(user.Id, user.Username, user.Emails.Select(e => e.Value).ToArray());
}
