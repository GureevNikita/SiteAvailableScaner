using SiteAvailableScanner.Domain.ValueObjects;

namespace SiteAvailableScanner.Domain.Entities;

public class User
{
    public Guid Id { get; } = Guid.NewGuid();
    public List<EmailAddress> Emails { get; } = [];
    
    
    
    
    public List<Subscription_WILL_BE_DELETED> Subscriptions_WILL_BE_DELETED { get; set; }
}