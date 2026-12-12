using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class User
{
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
        // TODO: валидация
        return Result<User>.Success(new User(Guid.NewGuid(), name));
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
        throw new NotImplementedException();
    }

    public Result RemoveEmail(EmailAddress email)
    {
        throw new NotImplementedException();
    }

    public Result ChangeUsername(string username)
    {
        throw new NotImplementedException();
    }
}