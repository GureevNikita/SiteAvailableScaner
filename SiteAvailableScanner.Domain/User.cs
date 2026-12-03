namespace SiteAvailableScanner.Domain;

public class User
{
    public Guid Id { get; init; }
    public List<Subscription> Subscriptions { get; set; } = [];
    public List<string> Emails { get; set; } = [];
}