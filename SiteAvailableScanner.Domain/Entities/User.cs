using SiteAvailableScanner.Domain.Results;
using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class User
{
    private readonly List<EmailAddress> _emails = [];

    public Guid Id { get; } = Guid.NewGuid();
    public string Username { get; private set;  }
    public IReadOnlyCollection<EmailAddress> Emails => _emails;

    private User(string name) => Username = name;

    public static Result<User> Create(string name)
    {
        throw new NotImplementedException();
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


    public List<Subscription_WILL_BE_DELETED> Subscriptions_WILL_BE_DELETED { get; set; }
}