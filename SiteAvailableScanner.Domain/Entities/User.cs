using SiteAvailableScanner.Domain.Errors;
using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class User
{
    private const int MaxUsernameLength = 50;

    private readonly List<EmailAddress> _emails = [];

    public Guid Id { get; }
    public string Username { get; private set; }
    public IReadOnlyCollection<EmailAddress> Emails => _emails;

    private User(Guid id, string name)
    {
        Id = id;
        Username = name;
    }

    public static Result<User> Create(string name)
    {
        var validation = ValidateUsername(name);
        if (validation.IsFailure)
            return Result<User>.Failure(validation.Error);

        return Result<User>.Success(new User(Guid.NewGuid(), name.Trim()));
    }
    
    /// <summary>Только для восстановления из хранилища. Валидацию не выполняет.</summary>
    public static User Restore(Guid id, string username, IEnumerable<EmailAddress> emails)
    {
        var user = new User(id, username);
        user._emails.AddRange(emails);
        return user;
    }

    public Result AddEmail(EmailAddress email)
    {
        if (_emails.Any(e => e.Value == email.Value))
            return Result.Failure(UserErrors.DuplicateEmail);

        _emails.Add(email);
        return Result.Success();
    }

    public Result RemoveEmail(EmailAddress email)
    {
        var existing = _emails.FirstOrDefault(e => e.Value == email.Value);
        if (existing is null)
            return Result.Failure(UserErrors.EmailNotFound);

        _emails.Remove(existing);
        return Result.Success();
    }

    public Result ChangeUsername(string username)
    {
        var validation = ValidateUsername(username);
        if (validation.IsFailure)
            return validation;

        Username = username.Trim();
        return Result.Success();
    }

    private static Result ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return Result.Failure(UserErrors.EmptyUsername);

        if (username.Trim().Length > MaxUsernameLength)
            return Result.Failure(UserErrors.UsernameTooLong);

        return Result.Success();
    }
}